# Architecture

`QAForge.Core` contains manual-run state, release-readiness, TestPilot, bug-report, import/template, CI, and portfolio-proof logic.

`QAForge.Web` exposes minimal ASP.NET Core endpoints and serves the evidence UI.

`QAForge.Tests` is an executable deterministic harness.

TestPilot is an integrated guided execution module inside QAForge. It does not autonomously operate applications or publish releases.
