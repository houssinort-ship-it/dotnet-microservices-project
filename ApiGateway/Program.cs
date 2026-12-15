using Ocelot.DependencyInjection;
using Ocelot.Middleware;

var builder = WebApplication.CreateBuilder(args);

// Route table: ocelot.json maps public /apigateway/* paths to the internal services.
builder.Configuration.AddJsonFile("ocelot.json", optional: false, reloadOnChange: true);

builder.Services.AddOcelot(builder.Configuration);

var app = builder.Build();

// Ocelot handles every request, so the gateway's own liveness probe is served before it.
app.Use(async (context, next) =>
{
    if (context.Request.Path.Equals("/health", StringComparison.OrdinalIgnoreCase))
    {
        context.Response.StatusCode = StatusCodes.Status200OK;
        await context.Response.WriteAsync("Healthy");
        return;
    }

    await next();
});

// Ocelot must be registered before the other middlewares so it can proxy matched routes.
await app.UseOcelot();

app.Run();
