using Android.App;
using Android.Runtime;
using Plugin.Firebase.CloudMessaging;

namespace RIoT2.Mobile
{
    [Application]
    public class MainApplication : MauiApplication
    {
        public MainApplication(IntPtr handle, JniHandleOwnership ownership)
            : base(handle, ownership)
        {
        }

        protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();

        // Runs for every process start, also when only the messaging service starts the app.
        public override void OnCreate()
        {
            base.OnCreate();
            ConfigurePushNotifications();
        }

        // Without a channel, Android 8+ drops the notification the plugin builds for a push
        // received while the app is in the foreground.
        private void ConfigurePushNotifications()
        {
            var channelId = GetString(Resource.String.notification_channel_id);
            if (OperatingSystem.IsAndroidVersionAtLeast(26) &&
                GetSystemService(NotificationService) is NotificationManager manager)
            {
                manager.CreateNotificationChannel(new NotificationChannel(
                    channelId, GetString(Resource.String.notification_channel_name), NotificationImportance.High));
            }

            FirebaseCloudMessagingImplementation.ChannelId = channelId;
            FirebaseCloudMessagingImplementation.SmallIconRef = Resource.Drawable.ic_notification;
        }
    }
}
