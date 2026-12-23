using System.Diagnostics;
using System.Diagnostics.Metrics;
using backend.Interfaces;
using backend.Repositories;
using backend.Services;
using Microsoft.EntityFrameworkCore;
using backend.DataStructures;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;
using OpenTelemetry;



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



// OpenTelemetry setup 

// Custom metrics for application
var sentMessageMeter = new Meter("OtPrGrYa.Example", "1.0.0");
var countSentMessages = sentMessageMeter.CreateCounter<int>("messages.count",
    description: "Counts the number of messages sent.");
// Custom Activity source for application
var messageActivitySource = new ActivitySource("OtPrGrJa.Example");



var telemetry = builder.Services.AddOpenTelemetry()
    .WithMetrics(metrics => metrics
        .AddAspNetCoreInstrumentation()
        .AddMeter("System.Runtime"))
    .WithTracing(tracing => tracing
        .AddAspNetCoreInstrumentation(options =>
            options.Filter = context => !context.Request.Path.StartsWithSegments("/health")
        )
    )
    .WithLogging(_ => { },
        logging => logging.IncludeFormattedMessage = true);

if (builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"] is not null)
{
    telemetry.UseOtlpExporter();
}
      
    
    


builder.Services.AddSingleton<IBackgroundTaskQueue, BackgroundTaskQueue>();

builder.Services.AddHostedService<QueuedHostedService>();

var app = builder.Build();

await using (var dbConnectCheck = app.Services.CreateAsyncScope())
{
    var scopedDbContext = dbConnectCheck.ServiceProvider.GetRequiredService<AppDbContext>();
    Console.WriteLine(await scopedDbContext.Database.CanConnectAsync() ? "Connected!" : "Could not connect.");
}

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

public partial class Program { }
