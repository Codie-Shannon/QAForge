var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.MapGet("/health", () => Results.Ok(new
{
    status = "GeneratedBaseline",
    project = "QAForge"
}));

app.Run();

public partial class Program { }
