namespace QAForge.Core;

public sealed record TestPilotStep(
    int Order,
    string Action,
    string Expected,
    bool RequiresEvidence);

public sealed record TestPilotSession(
    string Id,
    string CaseId,
    int CurrentStep,
    IReadOnlyList<TestPilotStep> Steps,
    IReadOnlyList<string> EvidenceIds,
    string State);

public sealed class TestPilotEngine
{
    public TestPilotSession Start(string caseId, IReadOnlyList<TestPilotStep> steps) =>
        new(
            "TP-" + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant(),
            caseId,
            0,
            steps.OrderBy(x => x.Order).ToArray(),
            Array.Empty<string>(),
            "Running");

    public TestPilotSession AttachEvidence(TestPilotSession session, string evidenceId) =>
        session with
        {
            EvidenceIds = session.EvidenceIds
                .Append(evidenceId)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray()
        };

    public TestPilotSession Advance(TestPilotSession session)
    {
        var next = session.CurrentStep + 1;
        return session with
        {
            CurrentStep = next,
            State = next >= session.Steps.Count ? "Completed" : "Running"
        };
    }

    public BugReport CreateBug(
        TestCase testCase,
        TestResult result,
        IReadOnlyList<TestPilotStep> steps)
    {
        if (result.Status != TestStatus.Failed)
            throw new InvalidOperationException("Bug reports require a failed test result.");

        return new(
            "BUG-" + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant(),
            testCase.Title + " failed",
            testCase.Severity,
            string.Join(Environment.NewLine, steps.OrderBy(x => x.Order).Select(x => $"{x.Order}. {x.Action}")),
            result.EvidenceIds);
    }
}
