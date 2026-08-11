using QAForge.Core;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<PlanEngine>();
builder.Services.AddSingleton<TestPilotEngine>();

var app = builder.Build();
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGet("/health", () => Results.Ok(new
{
    status = "Healthy",
    project = "QAForge",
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

app.MapFallbackToFile("overview.html");
app.Run();

public sealed record TestPilotStart(string CaseId, IReadOnlyList<TestPilotStep> Steps);
public sealed record BugRequest(TestCase TestCase, TestResult Result, IReadOnlyList<TestPilotStep> Steps);
public partial class Program { }
