using Gateway;
using Ocelot.DependencyInjection;
using Ocelot.Middleware;
using Ocelot.Provider.Consul;
using Ocelot.Provider.Polly;

var builder = WebApplication.CreateBuilder(args);

// toate regulile de rutare stau in ocelot.json
builder.Configuration.AddJsonFile("ocelot.json", optional: false, reloadOnChange: true);
// in cloud putem suprascrie setari din ocelot.json cu variabile de mediu
// ex. GlobalConfiguration__BaseUrl, GlobalConfiguration__ServiceDiscoveryProvider__Port
builder.Configuration.AddEnvironmentVariables();

builder.Services.AddOcelot(builder.Configuration)
    .AddConsul<IpConsulServiceBuilder>()   // inainte era .AddConsul()
    .AddPolly();
var app = builder.Build();


// Ocelot cere header-ul ClientId pentru rate limiting.
// Daca lipseste, identificam clientul dupa IP: intai IP-ul real din X-Forwarded-For
// (in cloud cererile trec printr-un proxy), altfel IP-ul conexiunii.
app.Use(async (context, next) =>
{
    if (!context.Request.Headers.ContainsKey("ClientId"))
    {
        var forwarded = context.Request.Headers["X-Forwarded-For"].FirstOrDefault();
        var clientIp = forwarded?.Split(',')[0].Trim()
            ?? context.Connection.RemoteIpAddress?.ToString()
            ?? "anonim";
        context.Request.Headers["ClientId"] = clientIp;
    }
    await next();
});


await app.UseOcelot();
app.Run();
