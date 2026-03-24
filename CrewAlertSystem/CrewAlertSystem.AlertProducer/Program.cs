using Amazon.SQS;
using CrewAlertSystem.AlertProducer;
using LocalStack.Client.Extensions;
using System.Text.Json;
using CrewAlertSystem.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);

// Add shared telemetry, health checks and service discovery
builder.AddServiceDefaults();

// Register LocalStack — reads the endpoint URL injected by Aspire automatically
// No hardcoded ports needed — Aspire injects the correct URL via environment variables
builder.Services.AddLocalStack(builder.Configuration);

// Register SQS client — LocalStack.Client.Extensions wires it to the correct endpoint
builder.Services.AddAwsService<IAmazonSQS>();

var app = builder.Build();

app.MapDefaultEndpoints();

// POST /alerts — receives an alert and publishes it to SQS
app.MapPost("/alerts", async (Alert alert, IAmazonSQS sqsClient) =>
{
    // Get the queue URL dynamically instead of hardcoding it
    var queueUrlResponse = await sqsClient.GetQueueUrlAsync("crew-alerts-queue");
    var queueUrl = queueUrlResponse.QueueUrl;

    // Serialize the alert to JSON so it can be sent as an SQS message body
    var messageBody = JsonSerializer.Serialize(alert);

    var request = new Amazon.SQS.Model.SendMessageRequest
    {
        QueueUrl = queueUrl,
        MessageBody = messageBody,

        // Add severity as a message attribute so receiver
        // can filter by severity without deserializing the body
        MessageAttributes = new Dictionary<string, Amazon.SQS.Model.MessageAttributeValue>
        {
            ["Severity"] = new Amazon.SQS.Model.MessageAttributeValue
            {
                DataType = "String",
                StringValue = alert.Severity
            }
        }
    };

    await sqsClient.SendMessageAsync(request);

    return Results.Ok(new { message = "Alert published successfully", alert });
});

app.Run();