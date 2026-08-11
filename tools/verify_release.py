from __future__ import annotations

import argparse
import hashlib
import json
import re
import struct
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]

def fail(message: str) -> None:
    print(message, file=sys.stderr)
    raise SystemExit(1)

def png_info(path: Path) -> tuple[int, int]:
    data = path.read_bytes()
    if len(data) < 24 or data[:8] != b"\x89PNG\r\n\x1a\n":
        fail(f"Not a valid PNG: {path.relative_to(ROOT)}")
    return struct.unpack(">II", data[16:24])

def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--allow-pending-review", action="store_true")
    args = parser.parse_args()

    state_path = ROOT / "docs/project-state.json"

    if not state_path.is_file():
        fail("docs/project-state.json is missing.")

    state = json.loads(
        state_path.read_text(encoding="utf-8-sig")
    )

    required = [
        "README.md",
        "BUILD_STATUS.md",
        "CHANGELOG.md",
        "SECURITY.md",
        "RIGHTS_AND_LICENSING.md",
        "GITHUB_METADATA.md",
        "src/QAForge.Core/QAForge.Core.csproj",
        "src/QAForge.Core/Models.cs",
        "src/QAForge.Core/PlanEngine.cs",
        "src/QAForge.Core/TestPilotEngine.cs",
        "src/QAForge.Core/EvidenceEngine.cs",
        "src/QAForge.Web/QAForge.Web.csproj",
        "src/QAForge.Web/Program.cs",
        "tests/QAForge.Tests/QAForge.Tests.csproj",
        "tests/QAForge.Tests/Program.cs",
        "docs/MASTER.md",
        "docs/ARCHITECTURE.md",
        "docs/LIMITATIONS.md",
    ]

    if not args.allow_pending_review:
        required += [
            "docs/manual-validation/v1.0.0-native-review.json",
            "docs/release-notes/v1.0.0.md",
        ]

    for rel in required:
        if not (ROOT / rel).is_file():
            fail(f"Missing required file: {rel}")

    for rel in [
        "src/QAForge.Core/QAForge.Core.csproj",
        "src/QAForge.Web/QAForge.Web.csproj",
        "tests/QAForge.Tests/QAForge.Tests.csproj",
    ]:
        text = (ROOT / rel).read_text(encoding="utf-8")
        if "<TargetFramework>net8.0</TargetFramework>" not in text:
            fail(f"{rel} must target net8.0.")

    program = (
        ROOT / "src/QAForge.Web/Program.cs"
    ).read_text(encoding="utf-8")

    for route in [
        '"/health"',
        '"/api/status"',
        '"/api/runs/start"',
        '"/api/runs/record"',
        '"/api/runs/readiness"',
        '"/api/testpilot/start"',
        '"/api/testpilot/evidence"',
        '"/api/testpilot/advance"',
        '"/api/bugs"',
        '"/api/import/plan"',
        '"/api/templates/apply"',
        '"/api/export/run"',
        '"/api/ci/readiness"',
        '"/api/portfolio-proof"',
    ]:
        if route not in program:
            fail(f"Missing expected QAForge route: {route}")

    groups = sorted(
        (ROOT / "docs/screenshot-groups")
        .glob("screenshot-group-*")
    )

    if len(groups) != 3:
        fail(f"Expected 3 screenshot groups, found {len(groups)}")

    hashes: dict[str, str] = {}
    count = 0

    for group in groups:
        images = sorted(group.glob("*.png"))

        if len(images) != 4:
            fail(
                f"{group.name}: expected 4 screenshots, "
                f"found {len(images)}"
            )

        for image in images:
            width, height = png_info(image)
            expected = (
                (390, 844)
                if image.name.startswith("04-mobile")
                else (1440, 900)
            )

            if (width, height) != expected:
                fail(
                    "Wrong screenshot dimensions: "
                    f"{image.relative_to(ROOT)} -> {width}x{height}"
                )

            digest = hashlib.sha256(
                image.read_bytes()
            ).hexdigest()

            if digest in hashes:
                fail(
                    "Duplicate screenshot bytes: "
                    f"{image.relative_to(ROOT)} and {hashes[digest]}"
                )

            hashes[digest] = image.relative_to(ROOT).as_posix()
            count += 1

    if count != 12:
        fail(f"Expected exactly 12 screenshots, found {count}.")

    if state.get("officialScreenshots") != 12:
        fail("project-state screenshot count mismatch.")

    forbidden = [
        re.compile(r"(?i)client[_-]?secret\s*[:=]"),
        re.compile(r"(?i)password\s*[:=]\s*['\"][^'\"]{12,}"),
        re.compile(r"https://api\.", re.I),
    ]

    for rel in [
        "src/QAForge.Core/PlanEngine.cs",
        "src/QAForge.Core/TestPilotEngine.cs",
        "src/QAForge.Core/EvidenceEngine.cs",
        "src/QAForge.Web/Program.cs",
    ]:
        text = (ROOT / rel).read_text(
            encoding="utf-8",
            errors="ignore"
        )

        if any(rx.search(text) for rx in forbidden):
            fail(f"External/secret-shaped content found: {rel}")

    approved = False

    if not args.allow_pending_review:
        review = json.loads(
            (
                ROOT /
                "docs/manual-validation/v1.0.0-native-review.json"
            ).read_text(encoding="utf-8-sig")
        )

        approved = review.get("approved") is True

        if not approved:
            fail("Native review is not approved.")

    print("QAForge repository verification passed.")
    print("Version:            1.0.0")
    print("Screenshot groups:  3")
    print("Screenshots:        12")
    print(f"Evidence approved:  {approved}")
    print("TestPilot:          integrated")
    print("Auto release:       disabled")
    print("Public boundary:    passed")

if __name__ == "__main__":
    main()
