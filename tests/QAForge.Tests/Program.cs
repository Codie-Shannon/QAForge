using QAForge.Core;

var passed = 0;
void Assert(bool condition, string name)
{
    if (!condition) throw new InvalidOperationException($"Assertion failed: {name}");
    passed++;
    Console.WriteLine($"PASS {passed:00} {name}");
}

var plan = new TestPlan(
    "PLAN-1",
    "Synthetic release",
    new[]
    {
        new TestCase("TC-1", "Open dashboard", "Dashboard loads", "High"),
        new TestCase("TC-2", "Export report", "Report downloads", "Medium")
    });

var plans = new PlanEngine();
var run = plans.StartRun(plan);

Assert(run.Results.Count == 2, "run contains plan cases");
Assert(plans.ReleaseReadiness(run) == "NeedsReview", "untested run needs review");

run = plans.Record(run, "TC-1", TestStatus.Passed, "Good");
run = plans.Record(run, "TC-2", TestStatus.Failed, "Export missing", new[] { "EV-1" });

Assert(plans.ReleaseReadiness(run) == "NotReady", "failed run not ready");
Assert(run.Results.Single(x => x.CaseId == "TC-2").EvidenceIds.Count == 1, "evidence attached");

var pilot = new TestPilotEngine();
var session = pilot.Start(
    "TC-2",
    new[]
    {
        new TestPilotStep(1, "Open export", "Dialog opens", true),
        new TestPilotStep(2, "Save report", "File exists", true)
    });

Assert(session.State == "Running", "testpilot starts");
session = pilot.AttachEvidence(session, "EV-1");
Assert(session.EvidenceIds.Count == 1, "testpilot evidence");
session = pilot.Advance(session);
session = pilot.Advance(session);
Assert(session.State == "Completed", "testpilot completes");

var bug = pilot.CreateBug(
    plan.Cases[1],
    run.Results.Single(x => x.CaseId == "TC-2"),
    session.Steps);

Assert(bug.Severity == "Medium", "bug severity");
Assert(bug.EvidenceIds.Contains("EV-1"), "bug evidence");

var evidence = new EvidenceEngine();
var json = """{"id":"PLAN-2","name":"Imported","cases":[{"id":"TC-X","title":"Check","expected":"Ready","severity":"Low"}]}""";
Assert(evidence.ImportPlan(json).Cases.Count == 1, "plan import");
Assert(evidence.ExportRun(run).Contains("TC-2"), "run export");
Assert(evidence.GenerateBugList(plan, run, pilot).Count == 1, "bug list");
Assert(evidence.CiSummary(new CiResult("validate", "abc", "passed", 12, 0)) == "Ready", "ci ready");
Assert(evidence.CiSummary(new CiResult("validate", "abc", "failed", 11, 1)) == "NotReady", "ci failure");

Console.WriteLine($"QAFORGE TESTS PASSED {passed}/{passed}");
