using CommunityToolkit.Maui;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.Handlers;
using Microsoft.Maui.LifecycleEvents;
using Microsoft.Maui.Platform;
using SkiaSharp.Views.Maui.Controls.Hosting;
using TrainingDay.Maui.Controls;
using TrainingDay.Maui.Services;
using TrainingDay.Maui.ViewModels.Pages;
using TrainingDay.Maui.Views;

namespace TrainingDay.Maui
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .UseMauiCommunityToolkit(static options =>
                {
                    App.Options = options;
                    options.SetPopupDefaults(new DefaultPopupSettings
                    {
                        CanBeDismissedByTappingOutsideOfPopup = true,
                        Padding = 4,
                        Margin = 10,
                        // because App.Current not exist yet
                        BackgroundColor = Settings.IsLightTheme ? Color.FromArgb("#f0f0f0") : Color.FromArgb("#1b1b1b")
                    });

                    options.SetPopupOptionsDefaults(new DefaultPopupOptionsSettings
                    {
                        CanBeDismissedByTappingOutsideOfPopup = true,
                    });
                })
#if IOS
                .RegisterFirebaseServices()
#endif
                .UseSkiaSharp()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("Inter-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("Inter-Semibold.ttf", "OpenSansSemibold");
                })
                .ConfigureMauiHandlers(handlers =>
                {
#if IOS
                    handlers.AddHandler<Shell, Platforms.iOS.CustomShellRenderer>();
#endif
                });

            builder.Services.AddSingleton<SettingsPage>();

            builder.Services.AddSingleton<BlogsPageViewModel>();
            builder.Services.AddSingleton<BlogsPage>();

            builder.Services.AddSingleton<TrainingsPageViewModel>();
            builder.Services.AddSingleton<TrainingsPage>();

            builder.Services.AddSingleton<TrainingExercisesPageViewModel>();
            builder.Services.AddSingleton<TrainingExercisesPage>();

            builder.Services.AddSingleton<IDataService, DataService>();
            builder.Services.AddSingleton<IExerciseImageService>(_ => new ExerciseImageService(App.Database));
            builder.Services.AddSingleton<WorkoutService>();
            builder.Services.AddSingleton<IWorkoutQuestinariumService>(_ => new WorkoutQuestinariumService(App.Database));
            builder.Services.AddSingleton<IPreparedWorkoutService>(_ => new PreparedWorkoutService(App.Database));
            builder.Services.AddTransient<PreparedTrainingsPageViewModel>();
            builder.Services.AddTransient<PreparedTrainingsPage>();
            builder.Services.AddTransient<PreparedWorkoutPreviewPageViewModel>();
            builder.Services.AddTransient<PreparedWorkoutPreviewPage>();
            builder.Services.AddSingleton<IProgressService>(_ => new ProgressService(App.Database));
            builder.Services.AddTransient<ProgressPageViewModel>();
            builder.Services.AddTransient<ProgressPage>();
            builder.Services.AddTransient<ExerciseProgressPageViewModel>();
            builder.Services.AddTransient<ExerciseProgressPage>();

            builder.Services.AddSingleton<IAuthService, AuthService>();
            builder.Services.AddSingleton<IUserSettingsService, HttpUserSettingsService>();

            builder.Services.AddSingleton<ISocialWorkoutsService, HttpSocialWorkoutsService>();
            builder.Services.AddSingleton<SocialWorkoutsPageViewModel>();
            builder.Services.AddSingleton<SocialWorkoutsPage>();

            builder.Services.AddSingleton<LoginPageViewModel>();
            builder.Services.AddSingleton<LoginPage>();
            builder.Services.AddSingleton<RegisterPageViewModel>();
            builder.Services.AddSingleton<RegisterPage>();
            builder.Services.AddSingleton<ForgotPasswordPageViewModel>();
            builder.Services.AddSingleton<ForgotPasswordPage>();

#if ANDROID
            builder.Services.AddTransient<IPushNotification, Platforms.Android.PushNotificationService>();
            builder.Services.AddSingleton<IRestSoundPlayer, Platforms.Android.RestSoundPlayer>();
#endif

#if IOS
            builder.Services.AddSingleton<IPushNotification, Platforms.iOS.PushNotificationService>();
            builder.Services.AddSingleton<IRestSoundPlayer, Platforms.iOS.RestSoundPlayer>();
#endif

            Microsoft.Maui.Handlers.EntryHandler.Mapper.AppendToMapping("NoUnderLine", (handler, entry) =>
            {
#if ANDROID
                handler.PlatformView.SetHighlightColor(Android.Graphics.Color.Transparent);
                handler.PlatformView.SetBackgroundColor(Android.Graphics.Color.Transparent);
                handler.PlatformView.BackgroundTintList = Android.Content.Res.ColorStateList.ValueOf(Android.Graphics.Color.Transparent);
#endif

#if IOS
                MapFormatting(handler, entry);
#endif

            });

            Microsoft.Maui.Handlers.SearchBarHandler.Mapper.AppendToMapping("Borderless", (handler, entry) =>
            {
#if ANDROID
                handler.PlatformView.SetBackgroundColor(Android.Graphics.Color.Transparent);
                handler.PlatformView.BackgroundTintList = Android.Content.Res.ColorStateList.ValueOf(Android.Graphics.Color.Transparent);
#endif

#if IOS
                MapSearchFormatting(handler, entry);
#endif

            });

            Microsoft.Maui.Handlers.PickerHandler.Mapper.AppendToMapping("Borderless", (handler, entry) =>
            {
#if ANDROID
                handler.PlatformView.SetBackgroundColor(Android.Graphics.Color.Transparent);
                handler.PlatformView.BackgroundTintList = Android.Content.Res.ColorStateList.ValueOf(Android.Graphics.Color.Transparent);
#endif

#if IOS
                MapPickerFormatting(handler, entry);
#endif

            });

            return builder.Build();
        }

#if IOS

        private static void MapPickerFormatting(IPickerHandler handler, IPicker entry)
        {
            handler.PlatformView.BorderStyle = UIKit.UITextBorderStyle.None;

            // Update all of the attributed text formatting properties
            handler.PlatformView?.UpdateCharacterSpacing(entry);

            // Setting any of those may have removed text alignment settings,
            // so we need to make sure those are applied, too
            handler.PlatformView?.UpdateHorizontalTextAlignment(entry);
        }

        private static void MapFormatting(IEntryHandler handler, IEntry entry)
        {
            handler.PlatformView.BorderStyle = UIKit.UITextBorderStyle.None;

            handler.PlatformView?.UpdateMaxLength(entry);

            // Update all of the attributed text formatting properties
            handler.PlatformView?.UpdateCharacterSpacing(entry);

            // Setting any of those may have removed text alignment settings,
            // so we need to make sure those are applied, too
            handler.PlatformView?.UpdateHorizontalTextAlignment(entry);
        }
        
        private static void MapSearchFormatting(ISearchBarHandler handler, ISearchBar entry)
        {
            handler.PlatformView.SearchBarStyle = UIKit.UISearchBarStyle.Minimal;
        }

        private static MauiAppBuilder RegisterFirebaseServices(this MauiAppBuilder builder)
        {
            builder.ConfigureLifecycleEvents(events => {
                events.AddiOS(iOS => iOS.WillFinishLaunching((_, __) => {
                    Plugin.Firebase.Core.Platforms.iOS.CrossFirebase.Initialize();
                    Plugin.Firebase.CloudMessaging.FirebaseCloudMessagingImplementation.Initialize();
                    return false;
                }));
            });
            return builder;
        }
#endif
    }
}
