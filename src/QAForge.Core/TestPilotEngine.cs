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
    public TestPilotSession Start(
        string caseId,
        IReadOnlyList<TestPilotStep> steps)
    {
        if (string.IsNullOrWhiteSpace(caseId))
            throw new ArgumentException("Case id is required.", nameof(caseId));

        if (steps is null || steps.Count == 0)
            throw new ArgumentException("At least one TestPilot step is required.", nameof(steps));

        return new(
            "TP-" + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant(),
            caseId,
            0,
            steps
                .OrderBy(x => x.Order)
                .ToArray(),
            Array.Empty<string>(),
            "Running");
    }

    public TestPilotSession AttachEvidence(
        TestPilotSession session,
        string evidenceId)
    {
        if (session is null)
            throw new ArgumentNullException(nameof(session));

        if (string.IsNullOrWhiteSpace(evidenceId))
            return session;

        return session with
        {
            EvidenceIds = session.EvidenceIds
                .Append(evidenceId.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray()
        };
    }

    public TestPilotSession Advance(TestPilotSession session)
    {
        if (session is null)
            throw new ArgumentNullException(nameof(session));

        if (session.State == "Completed")
            return session;

        var current = session.Steps[
            Math.Min(
                session.CurrentStep,
                session.Steps.Count - 1)];

        if (
            current.RequiresEvidence &&
            session.EvidenceIds.Count == 0)
        {
            return session with
            {
                State = "NeedsEvidence"
            };
        }

        var next = session.CurrentStep + 1;

        return session with
        {
            CurrentStep = next,
            State = next >= session.Steps.Count
                ? "Completed"
                : "Running"
        };
    }

    public BugReport CreateBug(
        TestCase testCase,
        TestResult result,
        IReadOnlyList<TestPilotStep> steps)
    {
        if (result.Status != TestStatus.Failed)
        {
            throw new InvalidOperationException(
                "Bug reports require a failed test result.");
        }

        return new(
            "BUG-" + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant(),
            testCase.Title + " failed",
            testCase.Severity,
            string.Join(
                Environment.NewLine,
                steps
                    .OrderBy(x => x.Order)
                    .Select(x => $"{x.Order}. {x.Action}")),
            result.EvidenceIds);
    }
}
