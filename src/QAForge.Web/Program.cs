using QAForge.Core;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<PlanEngine>();
builder.Services.AddSingleton<TestPilotEngine>();
builder.Services.AddSingleton<EvidenceEngine>();

var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGet("/health", () => Results.Ok(new
{
    status = "Healthy",
    project = "QAForge",
    version = "1.0.0",
    mode = "Synthetic native portfolio environment"
}));

app.MapGet("/api/status", () => Results.Ok(new
{
    project = "QAForge",
    version = "1.0.0",
    screenshotGroups = 3,
    screenshots = 12,
    testPilot = "Integrated guided execution module",
    dataBoundary = "All projects, test plans, executions, screenshots, defects, CI results, and release decisions are synthetic."
}));

app.MapPost(
    "/api/runs/start",
    (
        TestPlan plan,
        PlanEngine engine) =>
            Results.Ok(engine.StartRun(plan)));

app.MapPost(
    "/api/runs/record",
    (
        RecordResultRequest request,
        PlanEngine engine) =>
            Results.Ok(
                engine.Record(
                    request.Run,
                    request.CaseId,
                    request.Status,
                    request.Notes,
                    request.EvidenceIds)));

app.MapPost(
    "/api/runs/readiness",
    (
        TestRun run,
        PlanEngine engine) =>
            Results.Ok(
                engine.ReleaseReadinessDetailed(run)));

app.MapPost(
    "/api/testpilot/start",
    (
        TestPilotStart request,
        TestPilotEngine engine) =>
            Results.Ok(
                engine.Start(
                    request.CaseId,
                    request.Steps)));

app.MapPost(
    "/api/testpilot/evidence",
    (
        TestPilotEvidenceRequest request,
        TestPilotEngine engine) =>
            Results.Ok(
                engine.AttachEvidence(
                    request.Session,
                    request.EvidenceId)));

app.MapPost(
    "/api/testpilot/advance",
    (
        TestPilotSession session,
        TestPilotEngine engine) =>
            Results.Ok(engine.Advance(session)));

app.MapPost(
    "/api/bugs",
    (
        BugRequest request,
        TestPilotEngine engine) =>
            Results.Ok(
                engine.CreateBug(
                    request.TestCase,
                    request.Result,
                    request.Steps)));

app.MapPost(
    "/api/import/plan",
    (
        ImportRequest request,
        EvidenceEngine engine) =>
            Results.Ok(
                engine.ImportPlan(
                    request.Json)));

app.MapPost(
    "/api/templates/apply",
    (
        TemplateRequest request,
        EvidenceEngine engine) =>
            Results.Ok(
                engine.FromTemplate(
                    request.Template,
                    request.PlanId)));

app.MapPost(
    "/api/export/run",
    (
        TestRun run,
        EvidenceEngine engine) =>
            Results.Text(
                engine.ExportRun(run),
                "application/json"));

app.MapPost(
    "/api/ci/readiness",
    (
        CiResult result,
        EvidenceEngine engine) =>
            Results.Ok(new
            {
                state = engine.CiSummary(result)
            }));

app.MapPost(
    "/api/portfolio-proof",
    (
        PortfolioProofRequest request,
        EvidenceEngine engine) =>
            Results.Ok(
                engine.BuildPortfolioProof(
                    request.Run,
                    request.Ci)));

app.MapFallbackToFile("overview.html");
app.Run();

public sealed record TestPilotStart(
    string CaseId,
    IReadOnlyList<TestPilotStep> Steps);

public sealed record TestPilotEvidenceRequest(
    TestPilotSession Session,
    string EvidenceId);

public sealed record BugRequest(
    TestCase TestCase,
    TestResult Result,
    IReadOnlyList<TestPilotStep> Steps);

public sealed record ImportRequest(string Json);

public sealed record TemplateRequest(
    TestTemplate Template,
    string PlanId);

public sealed record RecordResultRequest(
    TestRun Run,
    string CaseId,
    TestStatus Status,
    string Notes,
    IReadOnlyList<string>? EvidenceIds);

public sealed record PortfolioProofRequest(
    TestRun Run,
    CiResult Ci);

public partial class Program { }
