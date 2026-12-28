# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

TrainingDay is a cross-platform fitness training app built with .NET MAUI 10, targeting Android (API 26+) and iOS (15.0+). It uses MVVM, SQLite for local storage, and a REST API at `https://api.trainingday.space/api` for blogs, exercise library, and push notifications.

## Build & Test Commands

```bash
# Build
dotnet build TrainingDay.Maui.sln

# Run tests
dotnet test TrainingDay.Maui.Tests/TrainingDay.Maui.Tests.csproj

# Publish release
dotnet publish TrainingDay.Maui/TrainingDay.Maui.csproj -c Release -f net10.0-android
dotnet publish TrainingDay.Maui/TrainingDay.Maui.csproj -c Release -f net10.0-ios
```

## Architecture

### MVVM with Shell Navigation

- **Views** (`/Views/*.xaml`) — XAML pages, thin code-behind
- **ViewModels** (`/ViewModels/Pages/`) — business logic, extend `BaseViewModel` which implements `INotifyPropertyChanged` via `SetProperty`
- **Models** (`/Models/Database/`) — SQLite entity classes (Exercise, Training, TrainingExerciseItem, etc.)
- **AppShell.xaml** — tab-based shell navigation with registered routes

### Data Layer

- **Repository** (`/Services/Repository.cs`) — direct SQLite CRUD; synchronous by default (known issue: some methods block the UI thread)
- **IDataService / DataService** (`/Services/DataService.cs`) — REST HTTP client using RestSharp; fetches blogs, exercises, sends FCM tokens
- **Settings** (`/Extensions/Settings.cs`) — static wrapper around `Preferences` for key-value app config
- Database file name and other constants live in `ConstantKeys` (`/Extensions/ConstantKeys.cs`)

### Layering Rules

Dependencies point one way only: **Views / Controls → ViewModels → Services / Data (Repository, DataService) → Models**.

- `Services/`, `Data/` and `Models/` must never reference `Views/`, `Controls/` or `ViewModels/` (no `using TrainingDay.Maui.Controls` in the repository, etc.).
- Caching, invalidation and other data concerns belong in the data/service layer; controls and views only consume them.
- If a lower layer needs to notify the UI, expose an event / message (`WeakReferenceMessenger`) or a method the UI calls — don't call UI types directly.

### Coding Rules

- **No tuples** — neither `System.Tuple<...>` nor value tuples (`(A a, B b)`, `Item1`/`Item2`, `return (x, y)`). Use a named `record` instead (e.g. `TrainingExerciseWithExercise`, `MeasureWeightOption`). A type used only inside one class can be a `private sealed record` nested in it; shared ones go in `Models/`.
- **Document new features** — when a new feature is added (new page, popup, service, or user-visible behavior), update both `README.md` (feature list / user-facing description) and `CLAUDE.md` (e.g. the **Pages** section, architecture notes, key dependencies) in the same change.

### Dependency Injection

All services are registered in `MauiProgram.cs`. ViewModels are also registered there and resolved via constructor injection into pages.

### Commands

`AsyncRelayCommand` and `AsyncRelayCommand<T>` (`CommunityToolkit.Mvvm.Input`) prevent concurrent execution by default — use these for any async button handler instead of plain `Command`.

### Messaging

Cross-ViewModel communication uses `WeakReferenceMessenger` from `CommunityToolkit.Mvvm.Messaging`. Message types live in `/Models/Messages/`.

### Icons

UI icons are single-colour SVGs in `/Resources/Images/`: 24×24 viewBox, 2 px round stroke, `#3D4754`, no baked-in circles or `_dark` copies (exceptions: `circle_*`). Tint them with `IconTintColorBehavior`. `width` / `height` set the rasterized size: 24 for tab bar and `Button.ImageSource` icons, which are shown at their own size, 48 or 96 for the rest. Most come from Tabler Icons (MIT, notice in `/Resources/Raw/tabler-icons-license.txt`); take new ones from there too. Name files by meaning (`check`, `history`).

### Colours

One accent, orange (`Colors.xaml`). Fills use `Main` with **black** text or icons (white on it is unreadable). Accent text and outlines use `{AppThemeBinding Light={StaticResource MainText}, Dark={StaticResource Main}}`. `ActionButton` (filled) is for a screen's main action, `SecondActionButton` (outlined) for the others; green means done, red destructive. On Android, `MainActivity.UpdateSystemBars` paints the status bar area (`pageBackground` in `values` / `values-night`, keep it equal to `ContentPageBackgroundColor*`) and picks the bar icon colour, also when the theme changes at runtime.

### Localization

`LocalizationResourceManager` (`/Extensions/`) is a singleton that drives runtime culture switching. String resources are `.resx` files under `/Resources/Strings/` (English, Russian, German, Spanish, Portuguese); `AppResources.Designer.cs` is maintained by hand.

## Key Dependencies

| Purpose | Package |
|---|---|
| MVVM helpers | CommunityToolkit.Mvvm 8.4.0 |
| MAUI controls | CommunityToolkit.Maui 14.0.0 |
| SQLite ORM | sqlite-net-e 1.11.0 |
| Charts | SkiaSharp + Microcharts (local `/Plugins`) |
| HTTP | RestSharp 112.1.0 |
| Push notifications | Plugin.Firebase.CloudMessaging (iOS), Firebase Messaging (Android) |
| Analytics/crash | SentinelAnalytics.MAUI 1.0.7 |
| Testing | NUnit 3.14.0 + NUnit3TestAdapter |

## External Dependency

`TrainingDay.Common` is a sibling project at `../TrainingDay-Core/TrainingDay.Common/`. It must be present on disk for the solution to build.

## Pages

### TrainingsPage
**ViewModel:** `TrainingsPageViewModel`  
Main dashboard. Lists all user-created trainings grouped by category (tabs). Long-press a training for context menu (delete, duplicate, move). Navigates to `PreparedTrainingsPage` to add new trainings and to `TrainingExercisesPage` to edit an existing one.  
DB: reads `TrainingEntity`, `LastTrainingEntity` (last performed date).

### PreparedTrainingsPage
**ViewModel:** `PreparedTrainingsPageViewModel`  
Gallery of 30 built-in workouts (`PreparedWorkoutCatalog` in `Models/PreparedWorkouts/`) plus a "Create Custom" button and an AI questionnaire entry point. Goal chips (one selected) and a filter button with the number of active filters, which opens `PreparedWorkoutFilterSheet`: equipment the user has (a workout matches when it needs nothing else), length, level and target muscles. The sheet edits a draft (`PreparedWorkoutFilterViewModel`) with a live result count; only its main button applies it. Rules are in `PreparedWorkoutFilter.Matches`. The catalogue is loaded once per page instance; filters last until the page is left. Tapping a card opens `PreparedWorkoutPreviewPage`.  
To add a workout: an entry in `PreparedWorkoutCatalog` (exercises by `CodeNum`), name and description in every `AppResources*.resx` and the designer file, and an embedded photo in `Resources/Images/prepared`. Equipment comes from the exercise tags, targets are assigned by hand.  
DB: reads `ExerciseEntity`; "Create Custom" writes `TrainingEntity`, `TrainingExerciseEntity`.

### PreparedWorkoutPreviewPage
**ViewModel:** `PreparedWorkoutPreviewPageViewModel` (query parameter `PreparedWorkout`)  
Photo, description, length, level, equipment, muscles and exercises with their sets; supersets are marked. Nothing is saved until "Add to my trainings", which opens the new training in `TrainingExercisesPage`. `PreparedWorkoutService` builds the sets: their number from the catalogue, repetitions / time from the workout's level in `exercise_levels.json`, weights at 80 % of the level weight (the middle between the questionnaire's values for men and women).  
DB: writes `TrainingEntity`, `TrainingExerciseEntity`, `SuperSetEntity` (through `WorkoutWriter`, shared with the questionnaire).

### TrainingExercisesPage
**ViewModel:** `TrainingExercisesPageViewModel`  
Edit a training's exercise list. Supports drag-to-reorder, bulk select for copy/move/superset, inline name editing. Navigates to `ExerciseListPage` to pick exercises and opens `MoveOrCopyExercisesPopup` for bulk move/copy. "Make Training" button starts the workout. A superset is shown by a badge on the image ("1A": superset number + the exercise's letter, the same letter as in the workout), an orange line joining its neighbouring exercises, and a "Superset" caption on the first one. `TrainingViewModel.UpdateSuperSetMarks` calculates all of it from the order; it runs when `Exercises` changes and must be called after changing a `SuperSetId`. Creating a superset moves its exercises together (`JoinIntoSuperSet`); dragging one away later keeps it in the superset. In the superset mode the cards of superset exercises show an "unlink" button (saved at once, no confirmation; leaving a pair dissolves it), the others a checkbox. The bottom bar shows only "Done" until 2 exercises are selected, then also "Create superset (N)"; the line above it shows a hint, or what was removed with Undo (the last removal only, until the mode is closed).  
DB: reads/writes `TrainingEntity`, `TrainingExerciseEntity`; messaging: `ExercisesSelectFinishedMessage`.

### TrainingExerciseItemPage
**ViewModel:** none (uses `ExerciseView` control)  
Edit a single exercise's parameters within a training (sets, reps, weight, time). Sets are shown by `SetsView`, shared with the workout screen: one line per set with its number, "reps × weight unit" (or "N reps"), a pen that opens `SetEditSheet`, delete, and, only when `CanMarkDone` (a running workout), mark as done; "Add Set" copies the last one. `SetEditSheet` edits a draft (`SetEditViewModel`) that reaches the set only with Ok. Execution and Advice text are shown via `InstructionStepsView` (Execution: numbered steps, bullets for timed exercises; Advice: bullets; a paragraph for one sentence). Saves on toolbar button. Receives exercise data via Shell query parameters.  
DB: writes `TrainingExerciseEntity`.

### ExerciseItemPage
**ViewModel:** `ExerciseViewModel`  
Create or edit an exercise definition: name, image, targeted muscles, difficulty (1–3), type (Reps / Reps+Weight / Time), and three instruction sections. Shows a muscle-map overlay for muscle selection. Library exercises (`IsBaseExercise()`) are read-only except Favourite and can't be deleted, because `Repository.InitBasic` restores them on every launch. Deleting a custom exercise lists the trainings that use it and removes it from them after confirmation.  
DB: reads/writes `ExerciseEntity`; writes `ImageEntity`.

### ExerciseListPage
**ViewModel:** `ExerciseListPageViewModel`  
Browse and multi-select exercises to add to a training. Has a search bar and a filter button that opens `FilterPage`. Already-added exercises show a green checkmark. Sends `ExercisesSelectFinishedMessage` on confirm.  
DB: reads `ExerciseEntity`.

### FilterPage
**ViewModel:** `FilterPageViewModel`  
Filter exercises by equipment (none / barbell / dumbbell / resistance band — matched against the `CanDoAtHome` / `BarbellExist` / `DumbbellExist` / `ResistanceBandExist` exercise tags), difficulty, and muscles. Muscle selection uses a body image map plus muscle chips grouped by body area (`MuscleGroupCatalog` in `Models/MuscleGroup.cs`, one `MuscleGroupItem` card per group). Tapping a group header selects the whole group, or clears it if all its muscles are already selected; the header shows a tri-state box (none / some / all) and an "N of M" count. Single-muscle groups (Chest, Abs) have no chips. Sends `FilterAcceptedForExercisesMessage` on save.

### TrainingImplementPage
**Code-behind heavy** (`TrainingImplementPage.xaml.cs`)  
Active workout execution screen. Displays a step progress bar across exercises, and a `SuperSetControl` with the sets (`SetsView`) or the time. Ticking a set starts a rest automatically (`Settings.IsAutoRestEnabled`): `RestRules` decides when (in a superset only after a full round, never after the last set of the workout; **Finish** starts one only if no set was ticked) and what comes next. The rest is shown by `RestOverlay`, an in-page overlay with a large countdown, ±15 s and Finish rest. It's deliberately not a toolkit popup, because a modal page would re-run the page's lifecycle handlers. It sits next to the `TooltipControlContainer`, not inside, since the container hides its children. `RestTimer` counts by end time, so it survives suspension. In the last 5 seconds (`RestTimer.CountdownSeconds`) `IRestSoundPlayer` (one implementation per platform, `Resources/Raw/rest_beep.wav`) beeps once per second, unless turned off (`Settings.IsRestSoundEnabled`); it mixes with the user's music. There is no vibration. Tooltips introduce the buttons; new `Tooltips` enum values go at the end, because they are stored bit positions. Top bar: ✕ cancels the workout (with confirmation), centered elapsed time, Finish ends the whole workout (with confirmation) and skips every exercise that isn't finished, the current one included. The add-exercises button sits at the end of the steps row (`StepProgressBar.HeaderTrailingView`). Bottom buttons act on the current step: Skip, Rest (starts a rest manually, duration from `Settings.RestSeconds`), Finish. Bottom sheets (`InstructionsSheet`, `SetEditSheet`) derive from `BottomSheet` and are placed in the page. "How to do it" under the exercise image (hidden when the exercise has no texts) opens `InstructionsSheet`, an in-page bottom sheet with starting position, execution and advice; like `RestOverlay` it is not a popup. Buttons with a tooltip must be direct children of `TooltipControlContainer`. Shows confetti on completion, then a "New personal records" popup (`PopupBuilders.BuildNewRecordsPopup`) when `IProgressService.GetNewRecords` finds any: per exercise, the first of max weight → estimated 1RM (Reps+Weight), max reps (Reps) or best time (Time) that beats every earlier workout. An exercise done for the first time is not a record, and volume doesn't count. A failure here never blocks finishing. The running workout (`Items`, not `TrainingItem.Exercises`) is saved to a cache file every few seconds and when the app is stopped, so an app killed mid-workout resumes with its ticked sets and finished / skipped exercises.  
DB: writes `LastTrainingEntity`, `LastTrainingExerciseEntity`. API: `PostActionAsync`. Messaging: `IncomingTrainingAddedMessage`.

### HistoryTrainingPage
**ViewModel:** `HistoryTrainingPageViewModel`  
Paginated list of completed workouts grouped by recency (Week / Month / 3 Months / Half-Year / Year / Older). Tapping a row navigates to `HistoryTrainingExercisesPage`.  
DB: reads `LastTrainingEntity` with threshold-based pagination.

### HistoryTrainingExercisesPage
**ViewModel:** `HistoryTrainingPageViewModel` (shared)  
Detail view for a completed workout. Shows a summary card and all exercises with recorded results. Sticky "Start Again" button (re-creates a new training from the history entry); toolbar delete removes the history record.  
DB: reads `LastTrainingExerciseEntity`; deletes `LastTrainingEntity`.

### StatisticsPage
**ViewModel:** `StatisticsViewModel`  
Read-only achievement summary: total trainings, total exercises, total time, distinct-exercise percentage, most active weekday, top-3 most-performed exercises (gold/silver/bronze medals).  
DB: reads `LastTrainingEntity`, `LastTrainingExerciseEntity`, `ExerciseEntity`.
A "Progress" card at the top opens `ProgressPage`.

### ProgressPage
**ViewModel:** `ProgressPageViewModel`  
Per-exercise progress list. A row shows each exercise done in at least two workouts in the selected period (`ProgressPeriodSelector`: Month / 3 Months / Year / All), with its latest main-metric value, the change over the period (green / red badge) and a sparkline. Has a search bar. Sorted by most recently trained. Tapping a row opens `ExerciseProgressPage`.  
Data: `IProgressService` (`ProgressService.Build`) parses `LastTrainingExerciseEntity.WeightAndRepsString` into one `ExerciseProgressPoint` per workout. Library exercises are grouped by `CodeNum` and shown under their current localized name; custom ones (`CodeNum == 0`) are grouped by name. Weights are charted as stored (switching kg/lbs only changes the unit label).

### ExerciseProgressPage
**ViewModel:** `ExerciseProgressPageViewModel` (query parameter `Key`)  
One exercise's progress: period selector, metric chips (Reps+Weight: max weight / estimated 1RM (Epley) / volume / max reps; Reps: max reps / total reps; Time: best time), First / Latest / Change tiles, a Microcharts line chart (`ProgressChartBuilder`) and personal records over the whole history.

### WeightViewAndSetPage
**ViewModel:** `WeightViewAndSetPageViewModel`  
Body measurement tracker (weight, waist, hips). Period selector (Week → Year) drives a line chart comparing recorded values to goal. Values are entered inline and saved on unfocus.  
DB: reads/writes `WeightNoteEntity`. API: `PostActionAsync`.

### BlogsPage
**ViewModel:** `BlogsPageViewModel`  
List of news/blog posts fetched from the remote API and cached locally. Unread posts show a blue dot. Tapping navigates to `BlogItemPage`. New blogs are fetched on every page appearance.  
DB: reads/writes `BlogEntity`. API: `GetBlogsAsync`.

### BlogItemPage
**ViewModel:** `BlogViewModel`  
Full blog post rendered in a `WebView`. `BlogsPageViewModel.OpenBlog` fetches the full HTML content from the API on every open and caches it; if the request fails, the cached content is shown, or a toast when there is none.  
DB: writes `BlogEntity`. API: `GetBlogAsync`.

### SettingsPage
**ViewModel:** `DataManageViewModel` (for import/export)  
App configuration: language (en/ru/de/es/pt, triggers app restart), weight unit (kg/lbs), keep-screen-on toggle, start-rest-automatically toggle, rest time picker (`Settings.RestSeconds`), rest-countdown-sound toggle (`Settings.IsRestSoundEnabled`), show-exercise-advice toggle. Also exposes data export and import (`DataManageViewModel`): import first warns that it adds to existing data (importing twice duplicates it), then applies the whole file in one transaction and reports "Data imported" or "Import failed… nothing was changed". History of trainings deleted before the export is kept, unlinked (`TrainingId = 0`). Toolbar button navigates to `StatisticsPage`. Android-only donate link.  
Calls: `UpdateExerciseNameAndDescription()` on language change.

### WorkoutQuestinariumPage
**ViewModel:** `WorkoutQuestinariumPageViewModel`  
7-step wizard that collects user preferences (gender, goals, level, equipment, muscles, duration, techniques — shown in the array order of `questions_*.json`; each step's `number` is a stable `WorkoutQuestion` id, not its position) and builds a personalised training plan locally via `WorkoutQuestinariumService` (no API call). Answer `option` values in `questions_*.json` are enum names parsed into `WorkoutQuestinariumAnswers` (`/Models/Questions/`); muscle answers are `MuscleGroup` names, resolved to muscles via the same `MuscleGroupCatalog` the `FilterPage` uses; equipment is matched against exercise tags (`BarbellExist`, `DumbbellExist`, `BenchExist`, `MachineExist`, `PullUpBarExist`, `ResistanceBandExist`, `CanDoAtHome`).  Weight/reps or time per exercise come from the level (Beginner/Medium/Profi) entry in Common `Resources/exercise_levels.json` (kg, keyed by `CodeNum`), scaled by the goals (and by 0.6 for women) and converted to lbs if needed. Each step shows tappable answer cards (circle indicator for single choice, square for multiple choice; selection logic in `WorkoutQuestinariumStepViewModel.SelectVariantCommand`), a "Step N of M" counter and a hint; Next is disabled until something is selected. Back (button, toolbar arrow, Android hardware back) walks to the previous step and leaves the wizard on the first one. Step progress shown in `StepProgressBar`. Cancelling the name prompt keeps the user on the last step; on success it opens the new training in `TrainingExercisesPage`.  
DB: reads `ExerciseEntity`; writes `TrainingEntity`, `TrainingExerciseEntity`, `SuperSetEntity`.

### MoveOrCopyExercisesPopup (popup, not a page)
**Control:** `Controls/PopUp/MoveOrCopyExercisesPopup.xaml`, BindingContext `TrainingExercisesPageViewModel`  
Destination picker shown via `Shell.Current.ShowPopupAsync` when bulk-moving or bulk-copying exercises. Lists existing trainings; also has "Create New" and "Cancel". Dismissing it keeps the page's selection mode.  
DB: reads `TrainingEntity`; writes `TrainingExerciseEntity`.

---

## Known Performance Issues

`PERFORMANCE_ISSUES.md` documents 31 open issues. The highest-impact ones to be aware of:

- **Synchronous DB on UI thread** — `LoadData`/`LoadItems` calls in ViewModels block rendering; wrap with `Task.Run()`
- **N+1 queries** — `Repository.cs:247` loads all training exercises then queries each exercise individually; should use a JOIN or single WHERE clause
- **Missing DB transactions** — batch inserts/updates should be wrapped in `RunInTransaction`

## Platform-Specific Code

Platform implementations live under `Platforms/Android/` and `Platforms/iOS/`. Push notification handling (`IPushNotification`) has separate implementations per platform.
