using Android.App;
using Android.Content.PM;
using Android.Content.Res;
using Android.Graphics.Drawables;
using Android.OS;
using AndroidX.Core.View;

namespace TrainingDay.Maui
{
    [Activity(Theme = "@style/MainTheme", MainLauncher = true, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density, LaunchMode = LaunchMode.SingleTop)]
    public class MainActivity : MauiAppCompatActivity
    {
        protected override void OnCreate(Bundle? savedInstanceState)
        {
            base.OnCreate(savedInstanceState);
            CreateNotificationChannel();
            UpdateSystemBars(Resources?.Configuration);
        }

        // the activity isn't recreated when the theme changes (ConfigChanges.UiMode)
        public override void OnConfigurationChanged(Configuration newConfig)
        {
            base.OnConfigurationChanged(newConfig);
            UpdateSystemBars(newConfig);
        }

        /// <summary>Page colour behind the system bars, with dark icons in the light theme and light ones in the dark theme.</summary>
        private void UpdateSystemBars(Configuration? configuration)
        {
            if (Window == null || configuration == null)
            {
                return;
            }

            Window.SetBackgroundDrawable(new ColorDrawable(new Android.Graphics.Color(GetColor(Resource.Color.pageBackground))));

            var isLight = (configuration.UiMode & UiMode.NightMask) != UiMode.NightYes;
            var controller = WindowCompat.GetInsetsController(Window, Window.DecorView);
            controller.AppearanceLightStatusBars = isLight;
            controller.AppearanceLightNavigationBars = isLight;
        }

        public override void OnRequestPermissionsResult(int requestCode, string[] permissions, Permission[] grantResults)
        {
            Platform.OnRequestPermissionsResult(requestCode, permissions, grantResults);
            base.OnRequestPermissionsResult(requestCode, permissions, grantResults);
        }

        protected override void OnPostCreate(Bundle? savedInstanceState)
        {
            base.OnPostCreate(savedInstanceState);
        }

        internal static readonly string AppChannel = "Application";
        internal static readonly string SilentChannel = "Implementation";
        private void CreateNotificationChannel()
        {
            if (Build.VERSION.SdkInt < BuildVersionCodes.O)
            {
                // Notification channels are new in API 26 (and not a part of the
                // support library). There is no need to create a notification 
                // channel on older versions of Android.
                return;
            }

            var channel = new NotificationChannel(AppChannel, AppChannel, NotificationImportance.Max)
            {
                Description = AppChannel
            };
            var notificationManager = (NotificationManager)GetSystemService(NotificationService);
            notificationManager.CreateNotificationChannel(channel);


            var silent_channel = new NotificationChannel(SilentChannel, SilentChannel, NotificationImportance.Low)
            {
                Description = SilentChannel
            };
            notificationManager.CreateNotificationChannel(silent_channel);
        }
    }
}
