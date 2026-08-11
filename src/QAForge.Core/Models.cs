namespace QAForge.Core;

public enum TestStatus
{
    NotTested,
    Passed,
    Failed,
    Blocked
}

public sealed record TestCase(
    string Id,
    string Title,
    string Expected,
    string Severity);

public sealed record TestPlan(
    string Id,
    string Name,
    IReadOnlyList<TestCase> Cases);

public sealed record TestResult(
    string CaseId,
    TestStatus Status,
    string Notes,
    IReadOnlyList<string> EvidenceIds);

public sealed record TestRun(
    string Id,
    string PlanId,
    DateTimeOffset StartedAt,
    IReadOnlyList<TestResult> Results);

public sealed record BugReport(
    string Id,
    string Title,
    string Severity,
    string Reproduction,
    IReadOnlyList<string> EvidenceIds);

public sealed record CiResult(
    string Workflow,
    string Commit,
    string State,
    int Passed,
    int Failed);
