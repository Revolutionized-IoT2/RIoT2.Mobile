using System.Threading.Tasks;

namespace RIoT2.Mobile.Services
{
    /// <summary>
    /// Manages Firebase Cloud Messaging: initialization, token handling, and
    /// topic subscriptions, mirroring the legacy FirebaseService behavior.
    /// </summary>
    public interface IPushNotificationService
    {
        /// <summary>
        /// Requests notification permission, retrieves the FCM token, wires up
        /// message handlers (including deep-link handling for tapped
        /// notifications), and applies the current topic subscriptions.
        /// Safe to call multiple times; initialization runs only once.
        /// </summary>
        Task InitializeAsync();

        /// <summary>
        /// Subscribes/unsubscribes to the "alerts" and "notifications" topics
        /// based on the current user settings, then asks for the notification
        /// permission (Android 13+) when either topic is enabled.
        /// </summary>
        Task UpdateChannelSubscriptionsAsync();
    }
}