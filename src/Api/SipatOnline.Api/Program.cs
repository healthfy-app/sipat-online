using SipatOnline.Api.Hosting;
using SipatOnline.Api.Hosting.Commands;

var builder = WebApplication.CreateBuilder(args);
builder.AddSipatLogging();
builder.AddSipatObservability();
builder.AddSipatHttp();
builder.AddSipatModules();

var app = builder.Build();
if (await app.RunCommandAsync(args)) return;

app.UseSipatPipeline();
app.MapSipatEndpoints();
app.Run();

public partial class Program;
