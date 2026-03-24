using Amazon;
using Aspire.Hosting.LocalStack.Container;


var builder = DistributedApplication.CreateBuilder(args);

// Configure the AWS SDK to use LocalStack
// We point it to us-east-1 which is the default LocalStack region
var awsConfig = builder.AddAWSSDKConfig()
    .WithProfile("default")
    .WithRegion(RegionEndpoint.USEast1);


// Start a LocalStack Docker container automatically
// Session lifetime means the container is cleaned up when you stop debugging
var localStack = builder.AddLocalStack("aws-local",
    awsConfig: awsConfig,
    configureContainer: container =>
    {
        // Container resets every time we restart the app — good for POC
        container.Lifetime = ContainerLifetime.Session;

        // Show detailed logs so we can see SQS activity in the dashboard
        container.DebugLevel = 1;
        container.LogLevel = LocalStackLogLevel.Debug;
    });

// Register AlertProducer — the service that publishes alerts to SQS
builder.AddProject<Projects.CrewAlertSystem_AlertProducer>("alertproducer")
    .WithReference(awsConfig);

// Register NotificationHub — the service that polls SQS and broadcasts via SignalR
builder.AddProject<Projects.CrewAlertSystem_NotificationHub>("notificationhub")
    .WithReference(awsConfig);

// This single call auto-configures all services to use LocalStack
// instead of real AWS — no code changes needed in the services themselves
builder.UseLocalStack(localStack);


builder.Build().Run();