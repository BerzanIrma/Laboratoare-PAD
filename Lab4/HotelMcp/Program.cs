using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

// Server MCP local pentru sistemul de hoteluri din Lab 4.
// Asistentul AI (Claude Desktop, VS Code, MCP Inspector) porneste acest program
// si vorbeste cu el prin stdin/stdout (transport stdio).
// Tool-urile trimit cereri HTTP la Gateway-ul din Azure.

var builder = Host.CreateApplicationBuilder(args);

// stdout e rezervat mesajelor MCP, deci toate logurile merg pe stderr
builder.Logging.AddConsole(o => o.LogToStandardErrorThreshold = LogLevel.Trace);

// Adresa Gateway-ului: din variabila HOTEL_API_URL, altfel Gateway-ul din Azure
var apiUrl = Environment.GetEnvironmentVariable("HOTEL_API_URL")
    ?? "https://gateway.kindplant-cbb450f1.polandcentral.azurecontainerapps.io/";
if (!apiUrl.EndsWith('/')) apiUrl += "/";

// Un singur HttpClient pentru toate tool-urile; SDK-ul il da ca parametru tool-urilor
builder.Services.AddSingleton(_ =>
{
    var client = new HttpClient { BaseAddress = new Uri(apiUrl), Timeout = TimeSpan.FromSeconds(20) };
    // Gateway-ul face rate limiting dupa ClientId; serverul MCP are identitatea lui
    client.DefaultRequestHeaders.Add("ClientId", "mcp-server");
    return client;
});

builder.Services
    .AddMcpServer()
    .WithStdioServerTransport()
    .WithToolsFromAssembly();

await builder.Build().RunAsync();
