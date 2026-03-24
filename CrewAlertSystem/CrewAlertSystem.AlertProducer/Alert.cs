namespace CrewAlertSystem.AlertProducer
{
    public class Alert
    {
        // Who is sending the alert (e.g. "Captain", "Engineer")
        public string Sender { get; set; } = string.Empty;

        // The alert message content
        public string Message { get; set; } = string.Empty;

        // Severity level: Info, Warning, Critical
        public string Severity { get; set; } = "Info";

        // When the alert was created
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
