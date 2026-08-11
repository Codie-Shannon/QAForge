namespace QAForge.Core;

public sealed class PlanEngine
{
    public TestRun StartRun(TestPlan plan)
    {
        if (plan is null)
            throw new ArgumentNullException(nameof(plan));

        if (string.IsNullOrWhiteSpace(plan.Id))
            throw new ArgumentException("Plan id is required.", nameof(plan));

        if (plan.Cases.Count == 0)
            throw new ArgumentException("At least one test case is required.", nameof(plan));

        return new(
            "RUN-" + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant(),
            plan.Id,
            DateTimeOffset.UtcNow,
            plan.Cases
                .Select(
                    x => new TestResult(
                        x.Id,
                        TestStatus.NotTested,
                        string.Empty,
                        Array.Empty<string>()))
                .ToArray());
    }

    public TestRun Record(
        TestRun run,
        string caseId,
        TestStatus status,
        string notes,
        IReadOnlyList<string>? evidenceIds = null)
    {
        if (run is null)
            throw new ArgumentNullException(nameof(run));

        if (!run.Results.Any(
                x => x.CaseId.Equals(
                    caseId,
                    StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException(
                "Test case does not belong to the run.");
        }

        var updated = run.Results
            .Select(
                x => x.CaseId.Equals(
                    caseId,
                    StringComparison.OrdinalIgnoreCase)
                    ? x with
                    {
                        Status = status,
                        Notes = notes?.Trim() ?? string.Empty,
                        EvidenceIds = evidenceIds?
                            .Where(x => !string.IsNullOrWhiteSpace(x))
                            .Distinct(StringComparer.OrdinalIgnoreCase)
                            .ToArray()
                            ?? Array.Empty<string>()
                    }
                    : x)
            .ToArray();

        return run with { Results = updated };
    }

    public string ReleaseReadiness(TestRun run) =>
        ReleaseReadinessDetailed(run).State;

    public ReleaseReadinessSummary ReleaseReadinessDetailed(TestRun run)
    {
        if (run is null)
            throw new ArgumentNullException(nameof(run));

        var passed = run.Results.Count(x => x.Status == TestStatus.Passed);
        var failed = run.Results.Count(x => x.Status == TestStatus.Failed);
        var blocked = run.Results.Count(x => x.Status == TestStatus.Blocked);
        var notTested = run.Results.Count(x => x.Status == TestStatus.NotTested);

        var state =
            failed > 0 ? "NotReady" :
            blocked > 0 || notTested > 0 ? "NeedsReview" :
            "Ready";

        return new(
            state,
            passed,
            failed,
            blocked,
            notTested,
            new[]
            {
                "passed:" + passed,
                "failed:" + failed,
                "blocked:" + blocked,
                "notTested:" + notTested
            });
    }
}
