using Amazon.SQS;
using Amazon.SQS.Model;
using CrewAlertSystem.NotificationHub;
using LocalStack.Client.Extensions;
using CrewAlertSystem.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);

// Add shared telemetry, health checks and service discovery
builder.AddServiceDefaults();

// Register LocalStack — reads endpoint URL injected by Aspire automatically
// No hardcoded ports — Aspire injects the correct URL via environment variables
builder.Services.AddLocalStack(builder.Configuration);

// Register SQS client — LocalStack.Client.Extensions wires it to the correct endpoint
builder.Services.AddAwsService<IAmazonSQS>();

// Register SignalR — enables real-time push to connected browsers
builder.Services.AddSignalR();

// Register the background SQS polling service
builder.Services.AddHostedService<SqsPollingService>();

var app = builder.Build();

app.MapDefaultEndpoints();
app.UseStaticFiles();
app.MapHub<CrewAlertHub>("/hubs/crewalerts");
app.MapGet("/", () => Results.Redirect("/index.html"));

// Create the SQS queue on startup if it doesn't exist yet
using (var scope = app.Services.CreateScope())
{
    var sqsClient = scope.ServiceProvider.GetRequiredService<IAmazonSQS>();
    try
    {
        // CreateQueueAsync is idempotent — safe to call even if queue already exists
        await sqsClient.CreateQueueAsync(new CreateQueueRequest
        {
            QueueName = "crew-alerts-queue"
        });
        app.Logger.LogInformation("SQS queue 'crew-alerts-queue' is ready");
    }
    catch (Exception ex)
    {
        app.Logger.LogError(ex, "Failed to create SQS queue");
    }
}

app.Run();