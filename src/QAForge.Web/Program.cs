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
    version = "0.1.0",
    mode = "Synthetic generated baseline"
}));

app.MapPost("/api/runs/start", (TestPlan plan, PlanEngine engine) =>
    Results.Ok(engine.StartRun(plan)));

app.MapPost("/api/runs/readiness", (TestRun run, PlanEngine engine) =>
    Results.Ok(new { state = engine.ReleaseReadiness(run) }));

app.MapPost("/api/testpilot/start", (TestPilotStart request, TestPilotEngine engine) =>
    Results.Ok(engine.Start(request.CaseId, request.Steps)));

app.MapPost("/api/testpilot/advance", (TestPilotSession session, TestPilotEngine engine) =>
    Results.Ok(engine.Advance(session)));

app.MapPost("/api/bugs", (BugRequest request, TestPilotEngine engine) =>
    Results.Ok(engine.CreateBug(request.TestCase, request.Result, request.Steps)));

app.MapPost("/api/import/plan", (ImportRequest request, EvidenceEngine engine) =>
    Results.Ok(engine.ImportPlan(request.Json)));

app.MapPost("/api/export/run", (TestRun run, EvidenceEngine engine) =>
    Results.Text(engine.ExportRun(run), "application/json"));

app.MapPost("/api/ci/readiness", (CiResult result, EvidenceEngine engine) =>
    Results.Ok(new { state = engine.CiSummary(result) }));

app.MapFallbackToFile("overview.html");
app.Run();

public sealed record TestPilotStart(string CaseId, IReadOnlyList<TestPilotStep> Steps);
public sealed record BugRequest(TestCase TestCase, TestResult Result, IReadOnlyList<TestPilotStep> Steps);
public sealed record ImportRequest(string Json);
public partial class Program { }
