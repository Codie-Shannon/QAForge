namespace QAForge.Core;

public sealed class PlanEngine
{
    public TestRun StartRun(TestPlan plan) =>
        new(
            "RUN-" + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant(),
            plan.Id,
            DateTimeOffset.UtcNow,
            plan.Cases
                .Select(x => new TestResult(x.Id, TestStatus.NotTested, "", Array.Empty<string>()))
                .ToArray());

    public TestRun Record(
        TestRun run,
        string caseId,
        TestStatus status,
        string notes,
        IReadOnlyList<string>? evidenceIds = null)
    {
        var updated = run.Results
            .Select(x => x.CaseId == caseId
                ? x with
                {
                    Status = status,
                    Notes = notes,
                    EvidenceIds = evidenceIds ?? Array.Empty<string>()
                }
                : x)
            .ToArray();

        return run with { Results = updated };
    }

    public string ReleaseReadiness(TestRun run)
    {
        if (run.Results.Any(x => x.Status == TestStatus.Failed))
            return "NotReady";

        if (run.Results.Any(x => x.Status is TestStatus.NotTested or TestStatus.Blocked))
            return "NeedsReview";

        return "Ready";
    }
}
