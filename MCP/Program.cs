using MCP.Scrapers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

var builder = Host.CreateApplicationBuilder(args);

// MCP stdio uses stdout for protocol messages — redirect all logs to stderr
builder.Logging.AddConsole(options =>
{
    options.LogToStandardErrorThreshold = LogLevel.Trace;
});

builder.Services
    .AddMcpServer()
    .WithStdioServerTransport()
    .WithToolsFromAssembly(typeof(Program).Assembly);

builder.Services.AddMemoryCache();
builder.Services.AddHttpClient<ClassicDbScraper>(options =>
{
    options.Timeout = TimeSpan.FromSeconds(30);
});

await builder.Build().RunAsync();
