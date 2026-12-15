using System.Reflection;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using OrdersAPI.Consumers;
using OrdersAPI.Data;
using OrdersAPI.Messaging;

var builder = WebApplication.CreateBuilder(args);

// --- Services -------------------------------------------------------------
builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new Microsoft.OpenApi.OpenApiInfo
    {
        Title = "Orders API",
        Version = "v1",
        Description = "Order management microservice. Consumes ProductCreated events from RabbitMQ."
    });

    var xmlFile = Path.Combine(AppContext.BaseDirectory, $"{Assembly.GetExecutingAssembly().GetName().Name}.xml");
    if (File.Exists(xmlFile))
        options.IncludeXmlComments(xmlFile, includeControllerXmlComments: true);
});

builder.Services.AddHealthChecks();

var connectionString = builder.Configuration.GetConnectionString("OrdersAPIContext")
    ?? throw new InvalidOperationException("Connection string 'OrdersAPIContext' is not configured.");

builder.Services.AddDbContext<OrdersAPIContext>(options =>
    options.UseSqlServer(connectionString, sqlServer =>
    {
        sqlServer.EnableRetryOnFailure(maxRetryCount: 3, maxRetryDelay: TimeSpan.FromSeconds(5), errorNumbersToAdd: null);
    }));

var rabbitMqOptions = builder.Configuration.GetSection(RabbitMqOptions.SectionName).Get<RabbitMqOptions>()
    ?? new RabbitMqOptions();

builder.Services.AddMassTransit(configurator =>
{
    configurator.AddConsumer<ProductCreatedConsumer>();
    configurator.AddRabbitMqTransport(rabbitMqOptions);
});

var app = builder.Build();

// --- HTTP pipeline -------------------------------------------------------
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/swagger/v1/swagger.json", "Orders API v1"));

    if (app.Configuration.GetValue("Database:MigrateOnStartup", defaultValue: true))
    {
        using var scope = app.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<OrdersAPIContext>();
        await context.Database.MigrateAsync();
    }
}

app.UseHttpsRedirection();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();
