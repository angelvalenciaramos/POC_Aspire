namespace CrewAlertSystem.NotificationHub
{
    // Mirrors the Alert model from AlertProducer
    // We keep it separate to avoid tight coupling between services
    public class Alert
    {
        public string Sender { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string Severity { get; set; } = "Info";
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
