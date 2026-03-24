using Microsoft.AspNetCore.SignalR;

namespace CrewAlertSystem.NotificationHub
{
    // This is the SignalR Hub — the real-time communication endpoint
    // Browsers connect to this hub and listen for incoming alerts
    // A Hub is like a persistent two-way channel between server and browser
    public class CrewAlertHub : Hub
    {
        // Called automatically when a browser connects to the hub
        public override async Task OnConnectedAsync()
        {
            await base.OnConnectedAsync();
        }

        // Called automatically when a browser disconnects from the hub
        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            await base.OnDisconnectedAsync(exception);
        }
    }
}
