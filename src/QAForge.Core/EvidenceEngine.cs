using System.Text.Json;

namespace QAForge.Core;

public sealed class EvidenceEngine
{
    public TestPlan ImportPlan(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            throw new InvalidDataException("Plan JSON is required.");

        var plan = JsonSerializer.Deserialize<TestPlan>(
            json,
            new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

        if (
            plan is null ||
            string.IsNullOrWhiteSpace(plan.Id) ||
            string.IsNullOrWhiteSpace(plan.Name) ||
            plan.Cases.Count == 0)
        {
            throw new InvalidDataException(
                "Malformed or empty test plan.");
        }

        if (
            plan.Cases.Any(
                x =>
                    string.IsNullOrWhiteSpace(x.Id) ||
                    string.IsNullOrWhiteSpace(x.Title))
        )
        {
            throw new InvalidDataException(
                "Imported test cases require ids and titles.");
        }

        if (
            plan.Cases
                .GroupBy(
                    x => x.Id,
                    StringComparer.OrdinalIgnoreCase)
                .Any(x => x.Count() > 1)
        )
        {
            throw new InvalidDataException(
                "Imported test case ids must be unique.");
        }

        return plan;
    }

    public string ExportRun(TestRun run) =>
        JsonSerializer.Serialize(
            run,
            new JsonSerializerOptions
            {
                WriteIndented = true
            });

    public IReadOnlyList<BugReport> GenerateBugList(
        TestPlan plan,
        TestRun run,
        TestPilotEngine pilot)
    {
        var cases = plan.Cases.ToDictionary(
            x => x.Id,
            StringComparer.OrdinalIgnoreCase);

        return run.Results
            .Where(
                x =>
                    x.Status == TestStatus.Failed &&
                    cases.ContainsKey(x.CaseId))
            .Select(
                x => pilot.CreateBug(
                    cases[x.CaseId],
                    x,
                    new[]
                    {
                        new TestPilotStep(
                            1,
                            "Repeat the failed manual test",
                            cases[x.CaseId].Expected,
                            true)
                    }))
            .ToArray();
    }

    public string CiSummary(CiResult result) =>
        result.Failed > 0 ||
        !result.State.Equals(
            "passed",
            StringComparison.OrdinalIgnoreCase)
            ? "NotReady"
            : "Ready";

    public TestPlan FromTemplate(
        TestTemplate template,
        string planId)
    {
        if (template is null)
            throw new ArgumentNullException(nameof(template));

        if (string.IsNullOrWhiteSpace(planId))
            throw new ArgumentException("Plan id is required.", nameof(planId));

        return new(
            planId.Trim(),
            template.Name,
            template.Cases.ToArray());
    }

    public PortfolioProofSummary BuildPortfolioProof(
        TestRun run,
        CiResult ci)
    {
        var failed = run.Results.Count(
            x => x.Status == TestStatus.Failed);

        var evidenceCount = run.Results
            .SelectMany(x => x.EvidenceIds)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Count();

        var ciState = CiSummary(ci);

        return new(
            failed == 0 && ciState == "Ready"
                ? "ReviewReady"
                : "NeedsReview",
            run.Results.Count,
            failed,
            evidenceCount,
            ciState,
            new[]
            {
                "PASS/FAIL does not prove complete coverage.",
                "Human review remains required for release decisions.",
                "Synthetic portfolio evidence only."
            });
    }
}
