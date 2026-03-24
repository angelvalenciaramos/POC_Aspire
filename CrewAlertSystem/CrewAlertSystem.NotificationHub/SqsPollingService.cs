using Amazon.SQS;
using Amazon.SQS.Model;
using Microsoft.AspNetCore.SignalR;
using System.Text.Json;

namespace CrewAlertSystem.NotificationHub;

// A BackgroundService runs continuously in the background
// independently of HTTP requests — perfect for polling SQS
public class SqsPollingService : BackgroundService
{
    private readonly IAmazonSQS _sqsClient;
    private readonly IHubContext<CrewAlertHub> _hubContext;
    private readonly ILogger<SqsPollingService> _logger;

    // The URL of our SQS queue in LocalStack
    private const string QueueUrl = "http://localhost:4566/000000000000/crew-alerts-queue";

    // IHubContext lets us broadcast to all connected browsers
    // from outside the Hub class itself
    public SqsPollingService(
        IAmazonSQS sqsClient,
        IHubContext<CrewAlertHub> hubContext,
        ILogger<SqsPollingService> logger)
    {
        _sqsClient = sqsClient;
        _hubContext = hubContext;
        _logger = logger;
    }

    // This method runs continuously until the app stops
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("SQS Polling Service started — waiting for LocalStack...");

        // Wait until LocalStack is ready before starting to poll
        // LocalStack can take a few seconds to fully start inside Docker
        await WaitForLocalStackAsync(stoppingToken);

        _logger.LogInformation("LocalStack is ready — starting to poll SQS");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await PollAndBroadcastAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error polling SQS");

                // Wait a bit before retrying to avoid hammering a recovering service
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }

            // Wait 3 seconds between each poll
            await Task.Delay(TimeSpan.FromSeconds(3), stoppingToken);
        }
    }

    private async Task PollAndBroadcastAsync(CancellationToken stoppingToken)
    {
        // Get the queue URL dynamically — no hardcoded LocalStack port needed
        var queueUrlResponse = await _sqsClient.GetQueueUrlAsync("crew-alerts-queue", stoppingToken);
        var queueUrl = queueUrlResponse.QueueUrl;

        var request = new ReceiveMessageRequest
        {
            QueueUrl = queueUrl,
            MaxNumberOfMessages = 10,
            WaitTimeSeconds = 5,
            MessageAttributeNames = ["All"]
        };

        var response = await _sqsClient.ReceiveMessageAsync(request, stoppingToken);

        // Messages can be null if the queue is empty — guard against it
        if (response.Messages is null || response.Messages.Count == 0)
            return;


        foreach (var message in response.Messages)
        {
            var alert = JsonSerializer.Deserialize<Alert>(message.Body);

            if (alert is not null)
            {
                _logger.LogInformation(
                    "Broadcasting alert from {Sender} with severity {Severity}",
                    alert.Sender, alert.Severity);

                // Broadcast to all connected browser clients
                await _hubContext.Clients.All.SendAsync("ReceiveAlert", alert, stoppingToken);
            }

            // Delete the message after processing so SQS doesn't redeliver it
            await _sqsClient.DeleteMessageAsync(queueUrl, message.ReceiptHandle, stoppingToken);
        }
    }

    // Keeps trying to reach LocalStack until it responds
    // This handles the race condition where our app starts before Docker is ready
    private async Task WaitForLocalStackAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                // ListQueues is a lightweight call — we just use it to test connectivity
                await _sqsClient.ListQueuesAsync(new Amazon.SQS.Model.ListQueuesRequest(), stoppingToken);

                // If we get here LocalStack responded successfully
                return;
            }
            catch
            {
                _logger.LogWarning("LocalStack not ready yet — retrying in 3 seconds...");
                await Task.Delay(TimeSpan.FromSeconds(3), stoppingToken);
            }
        }
    }
}