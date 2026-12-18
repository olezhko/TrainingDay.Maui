using TrainingDay.Maui.Views;

namespace TrainingDay.Maui
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();

            Routing.RegisterRoute(nameof(TrainingExercisesPage), typeof(TrainingExercisesPage));
            Routing.RegisterRoute(nameof(TrainingsPage), typeof(TrainingsPage));
            Routing.RegisterRoute(nameof(TrainingExerciseItemPage), typeof(TrainingExerciseItemPage));
            Routing.RegisterRoute(nameof(TrainingImplementPage), typeof(TrainingImplementPage));
            Routing.RegisterRoute(nameof(HistoryTrainingPage), typeof(HistoryTrainingPage));
            Routing.RegisterRoute(nameof(PreparedTrainingsPage), typeof(PreparedTrainingsPage));
            Routing.RegisterRoute(nameof(PreparedWorkoutPreviewPage), typeof(PreparedWorkoutPreviewPage));
            Routing.RegisterRoute(nameof(WorkoutQuestinariumPage), typeof(WorkoutQuestinariumPage));

            Routing.RegisterRoute(nameof(WeightViewAndSetPage), typeof(WeightViewAndSetPage));
            Routing.RegisterRoute(nameof(ExerciseListPage), typeof(ExerciseListPage));
            Routing.RegisterRoute(nameof(ExerciseItemPage), typeof(ExerciseItemPage));
            Routing.RegisterRoute(nameof(FilterPage), typeof(FilterPage));

            Routing.RegisterRoute(nameof(BlogsPage), typeof(BlogsPage));
            Routing.RegisterRoute(nameof(BlogItemPage), typeof(BlogItemPage));

            Routing.RegisterRoute(nameof(SettingsPage), typeof(SettingsPage));
            Routing.RegisterRoute(nameof(StatisticsPage), typeof(StatisticsPage));
            Routing.RegisterRoute(nameof(ProgressPage), typeof(ProgressPage));
            Routing.RegisterRoute(nameof(ExerciseProgressPage), typeof(ExerciseProgressPage));

            Routing.RegisterRoute(nameof(SocialWorkoutsPage), typeof(SocialWorkoutsPage));
            Routing.RegisterRoute(nameof(SocialWorkoutDetailPage), typeof(SocialWorkoutDetailPage));

            Routing.RegisterRoute(nameof(LoginPage), typeof(LoginPage));
            Routing.RegisterRoute(nameof(RegisterPage), typeof(RegisterPage));
            Routing.RegisterRoute(nameof(ForgotPasswordPage), typeof(ForgotPasswordPage));
        }
    }
}
