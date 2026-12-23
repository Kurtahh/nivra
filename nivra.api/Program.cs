using System.Diagnostics;
using System.Diagnostics.Metrics;
using backend.Controllers;
using backend.Interfaces;
using backend.Repositories;
using backend.Services;
using Microsoft.EntityFrameworkCore;
using backend.DataStructures;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;
using OpenTelemetry;
using OpenTelemetry.Resources;


var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

builder.Services.AddDbContext<AppDbContext>((DbContextOptionsBuilder options) =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("PostgresConnection")));

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddScoped<IStepsRepo, StepsRepo>();
builder.Services.AddScoped<IStepsService, StepsService>();
builder.Services.AddScoped<IUserRepo, UserRepo>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IHealthTipRepo, HealthTipRepo>();
builder.Services.AddScoped<IHealthTipService, HealthTipService>();
builder.Services.AddScoped<ILeaderboardRepo, LeaderboardRepo>();
builder.Services.AddScoped<ILeaderboardService, LeaderboardService>();
builder.Services.AddScoped<IChatRepo, ChatRepo>();
builder.Services.AddScoped<IChatService, ChatService>();
builder.Services.AddScoped(typeof(IShopRepository<>), typeof(ShopRepository<>));
builder.Services.AddScoped<ISkinService, SkinService>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<IAccountService, AccountService>();
builder.Services.AddSingleton<MessageMetrics>();



// OpenTelemetry setup 


var otel = builder.Services.AddOpenTelemetry();

// Configure OpenTelemetry Resources with the application name
otel.ConfigureResource(resource => resource
    .AddService(serviceName: builder.Environment.ApplicationName));

// Add Metrics for ASP.NET Core and our custom metrics and export to Prometheus
otel.WithMetrics(metrics => metrics
    // Metrics provided by OpenTelemetry
    .AddAspNetCoreInstrumentation()
    .AddMeter(MessageMetrics.MeterName)
    // Metrics provided by ASP.NET Core in .NET 8
    .AddMeter("Microsoft.AspNetCore.Hosting")
    .AddMeter("Microsoft.AspNetCore.Server.Kestrel")
    // Metrics provided by System.Net libraries
    .AddMeter("System.Net.Http")
    .AddMeter("System.Net.NameResolution")
    .AddPrometheusExporter());






builder.Services.AddScoped<IFriendRepo, FriendRepo>();
builder.Services.AddScoped<IFriendService, FriendService>();

builder.Services.AddSingleton<IBackgroundTaskQueue, BackgroundTaskQueue>();

builder.Services.AddHostedService<QueuedHostedService>();

var app = builder.Build();

await using (var dbConnectCheck = app.Services.CreateAsyncScope())
{
    var scopedDbContext = dbConnectCheck.ServiceProvider.GetRequiredService<AppDbContext>();
    Console.WriteLine(await scopedDbContext.Database.CanConnectAsync() ? "Connected!" : "Could not connect.");

    if (scopedDbContext.Database.IsRelational())
    {
        await scopedDbContext.Database.MigrateAsync();
    }
}

// Configure the Prometheus scraping endpoint
app.MapPrometheusScrapingEndpoint();

app.UseCors("AllowFrontend");

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();

public partial class Program
{
    
}
