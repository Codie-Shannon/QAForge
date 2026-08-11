using QAForge.Core;

var passed = 0;

void Assert(bool condition, string name)
{
    if (!condition)
        throw new InvalidOperationException($"Assertion failed: {name}");

    passed++;
    Console.WriteLine($"PASS {passed:00} {name}");
}

var plan = new TestPlan(
    "PLAN-1",
    "Synthetic release",
    new[]
    {
        new TestCase(
            "TC-1",
            "Open dashboard",
            "Dashboard loads",
            "High"),
        new TestCase(
            "TC-2",
            "Export report",
            "Report downloads",
            "Medium")
    });

var plans = new PlanEngine();
var run = plans.StartRun(plan);

Assert(run.Results.Count == 2, "run contains plan cases");
Assert(plans.ReleaseReadiness(run) == "NeedsReview", "untested run needs review");

run = plans.Record(
    run,
    "TC-1",
    TestStatus.Passed,
    "Good",
    new[] { "EV-1", "EV-1" });

Assert(
    run.Results.Single(x => x.CaseId == "TC-1").EvidenceIds.Count == 1,
    "manual evidence de-duplicated");

run = plans.Record(
    run,
    "TC-2",
    TestStatus.Failed,
    "Export missing",
    new[] { "EV-2" });

Assert(plans.ReleaseReadiness(run) == "NotReady", "failed run not ready");

var readiness = plans.ReleaseReadinessDetailed(run);

Assert(
    readiness.Passed == 1 &&
    readiness.Failed == 1,
    "readiness counts");

var pilot = new TestPilotEngine();

var session = pilot.Start(
    "TC-2",
    new[]
    {
        new TestPilotStep(
            1,
            "Open export",
            "Dialog opens",
            true),
        new TestPilotStep(
            2,
            "Save report",
            "File exists",
            true)
    });

Assert(session.State == "Running", "testpilot starts");

session = pilot.Advance(session);

Assert(
    session.State == "NeedsEvidence",
    "required evidence blocks TestPilot advance");

session = pilot.AttachEvidence(session, "EV-2");
session = pilot.AttachEvidence(session, "EV-2");

Assert(
    session.EvidenceIds.Count == 1,
    "testpilot evidence de-duplicated");

session = pilot.Advance(session);

Assert(
    session.CurrentStep == 1 &&
    session.State == "Running",
    "testpilot advances after evidence");

session = pilot.Advance(session);

Assert(
    session.State == "Completed",
    "testpilot completes");

var bug = pilot.CreateBug(
    plan.Cases[1],
    run.Results.Single(x => x.CaseId == "TC-2"),
    session.Steps);

Assert(bug.Severity == "Medium", "bug severity");
Assert(bug.EvidenceIds.Contains("EV-2"), "bug evidence");
Assert(bug.Reproduction.Contains("Open export"), "bug reproduction");

var evidence = new EvidenceEngine();

var json = """
{
  "id": "PLAN-2",
  "name": "Imported",
  "cases": [
    {
      "id": "TC-X",
      "title": "Check",
      "expected": "Ready",
      "severity": "Low"
    }
  ]
}
""";

Assert(evidence.ImportPlan(json).Cases.Count == 1, "plan import");

var malformedRejected = false;

try
{
    evidence.ImportPlan(
        """{"id":"X","name":"Broken","cases":[]}""");
}
catch (InvalidDataException)
{
    malformedRejected = true;
}

Assert(malformedRejected, "malformed import rejected");
Assert(evidence.ExportRun(run).Contains("TC-2"), "run export");
Assert(evidence.GenerateBugList(plan, run, pilot).Count == 1, "bug list");

var template = new TestTemplate(
    "TPL-1",
    "Smoke template",
    plan.Cases);

Assert(
    evidence.FromTemplate(template, "PLAN-3").Cases.Count == 2,
    "template application");

var ciReady = new CiResult(
    "validate",
    "abc",
    "passed",
    12,
    0);

var ciFailed = new CiResult(
    "validate",
    "abc",
    "failed",
    11,
    1);

Assert(evidence.CiSummary(ciReady) == "Ready", "ci ready");
Assert(evidence.CiSummary(ciFailed) == "NotReady", "ci failure");

var proof = evidence.BuildPortfolioProof(run, ciReady);

Assert(
    proof.State == "NeedsReview" &&
    proof.FailedCases == 1 &&
    proof.Boundaries.Any(
        x => x.Contains("coverage", StringComparison.OrdinalIgnoreCase)),
    "portfolio proof boundary");

if (passed != 21)
    throw new InvalidOperationException($"Expected 20 tests, got {passed}.");

Console.WriteLine("QAFORGE TESTS PASSED 21/21");
