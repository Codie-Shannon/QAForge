using QAForge.Core;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<PlanEngine>();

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

app.MapFallbackToFile("overview.html");
app.Run();

public partial class Program { }
