using System.Text.Json;

namespace QAForge.Core;

public sealed class EvidenceEngine
{
    public TestPlan ImportPlan(string json)
    {
        var plan = JsonSerializer.Deserialize<TestPlan>(
            json,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        if (plan is null || string.IsNullOrWhiteSpace(plan.Id) || plan.Cases.Count == 0)
            throw new InvalidDataException("Malformed or empty test plan.");

        return plan;
    }

    public string ExportRun(TestRun run) =>
        JsonSerializer.Serialize(run, new JsonSerializerOptions { WriteIndented = true });

    public IReadOnlyList<BugReport> GenerateBugList(
        TestPlan plan,
        TestRun run,
        TestPilotEngine pilot)
    {
        var cases = plan.Cases.ToDictionary(x => x.Id, StringComparer.OrdinalIgnoreCase);

        return run.Results
            .Where(x => x.Status == TestStatus.Failed && cases.ContainsKey(x.CaseId))
            .Select(x => pilot.CreateBug(cases[x.CaseId], x, new[]
            {
                new TestPilotStep(1, "Repeat the failed manual test", cases[x.CaseId].Expected, true)
            }))
            .ToArray();
    }

    public string CiSummary(CiResult result) =>
        result.Failed > 0 || !result.State.Equals("passed", StringComparison.OrdinalIgnoreCase)
            ? "NotReady"
            : "Ready";
}
