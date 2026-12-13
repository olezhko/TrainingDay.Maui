using CommunityToolkit.Maui;
using CommunityToolkit.Mvvm.Messaging;
using SentinelAnalytics.Maui;
using System.Globalization;
using System.Net;
using TrainingDay.Maui.Extensions;
using TrainingDay.Maui.Models;
using TrainingDay.Maui.Models.Database;
using TrainingDay.Maui.Models.Messages;
using TrainingDay.Maui.Models.Notifications;
using TrainingDay.Maui.Models.Serialize;
using TrainingDay.Maui.Resources.Strings;
using TrainingDay.Maui.Services;
using TrainingDay.Maui.ViewModels;

namespace TrainingDay.Maui
{
    public partial class App : Application
    {
        private readonly IPushNotification notificationService;
        private readonly IDataService dataService;
        private bool isStarted;

        private static Repository database;
        private static object lockBase = new object();
        public static Options Options;

        public static Repository Database
        {
            get
            {
                lock (lockBase)
                {
                    database ??= new Repository(ConstantKeys.DatabaseName);
                    return database;
                }
            }
        }
        public bool IsTrainingNotFinished => Settings.IsTrainingNotFinished;
        public string MeasureOfWeight { get; set; }
        public ToolTipManager ToolTipManager { get; set; }

        public App(IPushNotification notificationService, IDataService dataService)
        {
            this.notificationService = notificationService;
            this.dataService = dataService;

            InitializeComponent();
            LocalizationResourceManager.Instance.SetCulture(Settings.GetLanguage());
            ToolTipManager = new ToolTipManager();
            MeasureOfWeight = GetMeasureOfWeight();

            AppDomain.CurrentDomain.UnhandledException += (sender, args) =>
            {
                Exception ex = (Exception)args.ExceptionObject;
                LoggingService.TrackError(ex);
                Thread.Sleep(300);
            };

            RequestedThemeChanged += (sender, args) => {
                Settings.IsLightTheme = App.Current.RequestedTheme == AppTheme.Light;
                App.Options.SetPopupDefaults(new DefaultPopupSettings
                {
                    CanBeDismissedByTappingOutsideOfPopup = true,
                    Padding = 4,
                    Margin = 10,
                    // because options not handle theme change
                    BackgroundColor = Settings.IsLightTheme ? Color.FromArgb("#f0f0f0") : Color.FromArgb("#1b1b1b")
                });
            };
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            var window = new Window(new AppShell());
            window.Created += OnWindowCreated;
            return window;
        }

        private void OnWindowCreated(object? sender, EventArgs e)
        {
            // Android can create the native window again (activity recreated), but the startup work must run once per process
            if (isStarted)
            {
                return;
            }

            isStarted = true;
            Settings.IsLightTheme = RequestedTheme == AppTheme.Light;

#if     DEBUG
            SentinelTracker.Initialize(ConstantKeys.SentinelTrackerProjectId, false);
#elif   RELEASE
            SentinelTracker.Initialize(ConstantKeys.SentinelTrackerProjectId, true);
#endif

            Settings.LastDatabaseSyncDateTime = Settings.LastDatabaseSyncDateTime.IsNotNullOrEmpty() ? Settings.LastDatabaseSyncDateTime : DateTime.Now.ToString(Settings.GetLanguage());

            Dispatcher.Dispatch(async () =>
            {
                await dataService.SendFirebaseTokenAsync(Settings.Token, CultureInfo.CurrentCulture.Name, TimeZoneInfo.Local.BaseUtcOffset.ToString());
                await dataService.PostActionAsync(Settings.Token, Common.Communication.MobileActions.Enter);
                await DownloadImagesAsync();
            });
        }

        private async Task DownloadImagesAsync()
        {
            HttpClient httpClient = new HttpClient();
            for (int i = 1; i <= ConstantKeys.ExerciseMaxCodeNum; i++)
            {
                try
                {
                    var urlToDownload = $"{ConstantKeys.ApiBaseUrl}/exercise_images/{i}.jpg";
                    var response = await httpClient.GetByteArrayAsync(urlToDownload);
                    if (response is null)
                        return;

                    var url = $"{i}";

                    ImageEntity image = App.Database.GetImage(url) ?? new ImageEntity();

                    if (image.Data?.Length != response.Length)
                    {
                        image.Data = response;
                        image.Url = url;

                        App.Database.SaveImage(image);
                    }
                }
                catch
                {
                }
            }
        }

        internal void SetIncomingFile(string data)
        {
            try
            {
                var vm = DataManageViewModel.LoadFromData(data);
                if (vm != null)
                {
                    new DataManageViewModel().ImportTraining(vm);
                    notificationService.Show(new PushMessage()
                    {
                        Id = PushMessagesExtensions.WorkoutAddedId,
                        Title = AppResources.WorkoutAddedString,
                        Message = vm.Title,
                        IsDisableSwipe = true,
                        IsSilent = false,
                        IsUpdateCurrent = false,
                        Data = null
                    });
                    WeakReferenceMessenger.Default.Send<IncomingTrainingAddedMessage>();
                    return;
                }
            }
            catch (Exception ex)
            {
                LoggingService.TrackError(ex);
            }

            notificationService.Show(new PushMessage()
            {
                Id = PushMessagesExtensions.WorkoutAddedId,
                Title = AppResources.Denied,
                Message = AppResources.WorkoutAddedErrorString,
                IsDisableSwipe = true,
                IsSilent = false,
                IsUpdateCurrent = false,
                Data = null
            });
        }

        private static string GetMeasureOfWeight()
        {
            return MeasureWeightOption.GetAll().First(item => (int)item.Type == Settings.WeightMeasureType).Name;
        }
    }
}
