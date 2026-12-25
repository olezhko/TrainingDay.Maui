# App Audit — what's wrong, confusing or unclear

_Audited 2026-12-13, version 1.3.5 (csproj 1.3.5.1). Rescanned 2026-12-20 (csproj 1.3.5.6, including uncommitted changes on `release/release_1.3.5`)._ This audit looks at behaviour, UX and data integrity: what a user runs into. It skips what `CLEAN_CODE_VIOLATIONS.md` and `PERFORMANCE_ISSUES.md` already cover. Paths are relative to `TrainingDay.Maui/`.

Severity: 🔴 data loss, privacy or wrong behaviour · 🟠 confusing or misleading · 🟡 polish

**Status after the 2026-12-20 rescan:** 26 items, 7 fixed (W-01, W-03, W-04, W-07, W-13, C-02, C-08), 4 partly fixed (W-16, C-01, C-09, C-10), 15 open, plus the docs section (open). Each open item has a "Still open" or "Progress" line under its title.

---

## 1. Wrong: bugs and data integrity

### ✅ W-01 — Custom exercises from shared workouts get merged into one exercise on each launch
*Fixed:* every custom-or-library check now goes through `IsBaseExercise()` / `MarkAsCustomExercise()` (`Extensions/ExerciseCodeNumExtensions.cs`, on `IExerciseWithCodeNum`), which treats the legacy `-1` as custom (not base). Incoming shared exercises are marked custom, `DeleteUnused` and Progress skip custom exercises, and backup import marks `-1` rows as custom. Old `-1` rows stay in the database but are read correctly. Exercises merged before this fix can't be split back.

`App.xaml.cs:199` saves every exercise that comes in from a shared `.trday` workout with `CodeNum = -1`. On each startup, `Repository.DeleteUnused` (`Services/Repository.cs:114`) groups exercises by `CodeNum` and skips only `0`, so it treats all `-1` exercises as duplicates. It keeps the first one, points every training at it, and **deletes the rest**. Import two shared workouts with custom exercises, restart the app, and they all become one exercise.
Progress (`ProgressService.cs:94-109`) also groups them under `code:-1`, and backup import (`DataManageViewModel`) can't map `-1` to a library exercise, so it silently drops them (`catch {}` at :164).
**Fix:** use `CodeNum = 0` for imported custom exercises, as everywhere else. Add a one-off migration that sets existing `-1` rows to `0`.

### 🔴 W-02 — Completed workouts are shared publicly by default, even for logged-out users
*Still open (rescan 2026-12-20):* `Settings.ShareCompletedWorkouts` still defaults to `true` (`Services/Settings.cs:172`).
`Settings.ShareCompletedWorkouts` defaults to **true** (`Services/Settings.cs:158`). `ShareWorkoutAsync` posts anonymously when nobody is logged in (`SocialWorkoutsService.cs:45`). So a fresh install publishes every finished workout to the public Feed. The user never opted in and may never have opened Settings.
**Fix:** default to `false`, ask once (for example after the first finished workout, or on first visit to the Feed tab), and mention it in the privacy policy.

### ✅ W-03 — Edits to built-in exercises are reverted, and deleted ones come back
`Repository.InitBasic` → `AddorUpdateExercise` (`Repository.cs:146-165`) overwrites name, description, muscles and tags of every library exercise on every launch, and re-creates any the user deleted. `ExerciseItemPage` lets the user edit and delete library exercises, and says "Saved" / "Deleted" when they do. On top of that, `App.DownloadImagesAsync` (`App.xaml.cs:110`) replaces a library exercise's photo whenever the server image size differs.
**Fix:** make library exercises read-only (offer "Duplicate as custom"), or store user overrides separately.
*Fixed:* the audit overstated the edit part. `ExerciseItemPage` already showed library exercises read-only (name, muscles, difficulty, type, instructions and the photo button are hidden or locked); only Favourite can change, and `AddorUpdateExercise` keeps it. The real gap was Delete: it is now hidden for library exercises (and `Remove_clicked` refuses them). Also, `ExerciseImageService.GetImageKey` now treats the legacy `-1` as custom (`new_{id}`), not as image key `"-1"`. Not done: "Duplicate as custom".

### ✅ W-04 — Import says "Saved" even when it failed
`DataManageViewModel.ImportData` calls `ApplyImportJson` (:56), which catches every exception (:75), then always shows the "Saved" toast. If the file is wrong or broken, the user is told it worked. `IsBusy` also stays `true` if `File.ReadAllText` throws.
Also:
- Import **merges** and never replaces, so restoring the same backup twice duplicates every workout, measurement and history entry. Nothing warns the user.
- History of trainings deleted before the export is skipped (:173). The backup had it, but the restore drops it, and with it Statistics and Progress.
- Single training-exercise rows that fail to map are swallowed (:164).
- No transaction: a failure halfway leaves a partial import.
- Export shows "Saved" from a `ContinueWith` on a background thread (:211), even if the user cancels the share sheet. The share sheet title is "Share workout", which is confusing for a full backup.

*Fixed:* `ApplyImportJson` now returns `bool` and runs in one transaction (`IRepository.RunInTransaction`), so a broken file changes nothing and the user sees "Import failed… Nothing was changed" instead of "Saved". `ImportData`/`ExportData` reset `IsBusy` in `finally`. Before picking the file, a dialog warns that import adds data and a second import duplicates it (merge itself is unchanged). History of deleted trainings is kept with `TrainingId = 0`, the same as "Start Again" already handles. Training-exercise rows use `TryGetValue` instead of an empty `catch`; a row whose superset is missing keeps the exercise, without the superset. Missing collections in old backups are treated as empty. Export no longer shows "Saved", and the share title is now "TrainingDay backup". The failure log no longer uploads the whole backup file to analytics.

### 🔴 W-05 — iOS swipe-back during a workout silently discards it
*Still open (rescan 2026-12-20):* Android back no longer does nothing: it closes an open bottom sheet, but still never asks to cancel. The iOS edge swipe still pops the page and `OnNavigatedFrom` (:263) still clears the workout.
`TrainingImplementPage.OnNavigatedFrom` (:257) clears the unfinished-workout state on any Pop, and its comment names "iOS swipe back". The nav bar is hidden, but the iOS edge swipe still pops the page with no confirmation, and the workout is gone. Android back is fully blocked (:290) with no feedback, which is the other extreme.
**Fix:** turn off the swipe gesture on this page, or confirm through `Shell.Navigating`. On Android, make back open the same "Cancel workout?" dialog.

### 🔴 W-06 — Starting a workout overwrites an unfinished one without asking
*Still open (rescan 2026-12-20):* `StartTraining` (`TrainingsPageViewModel.cs:305`) still never checks `HasUnfinishedTraining`.
`TrainingsPageViewModel.StartTraining` (:305) never checks `HasUnfinishedTraining`. The new `TrainingImplementPage` sets `IsTrainingNotFinished = true` and overwrites the same cache file, so the old in-progress workout is lost.
**Fix:** ask "Resume / Discard and start new" first.

### ✅ W-07 — A superset is still created after the "need 2 exercises" error
`TrainingExercisesPageViewModel.CreateSuperSet` (:265) shows the "Denied" alert when fewer than 2 exercises are selected but has no `return`. It then saves a `SuperSetEntity` holding 0 or 1 exercise. The message itself is also wrong: it says "more than 2", but the rule is "at least 2".
*Fixed:* `CreateSuperSet` now returns `false` without saving anything when fewer than 2 exercises are selected, and the page stays in selection mode so the user can pick more or cancel. The message now reads "Select at least 2 exercises to create a superset" in all five languages.

### 🔴 W-08 — News comes in Russian for most users
*Still open (rescan 2026-12-20):* The working copy (uncommitted) swaps the ids to English → 2, others → 1 (`DataService.cs:54`), the opposite of what this item assumes. Check against the API which id is English. It still depends on `Settings.CultureName`, which is empty until the user picks a language.
`DataService.GetBlogsAsync` (:52) chooses `cultureId = 1` (English) only when `Settings.CultureName` contains "en", and otherwise `2`. `CultureName` stays empty until the user changes the language picker, so **an English-device user who never opened Settings gets culture 2**. German, Spanish and Portuguese users always get culture 2.
**Fix:** derive the culture from `Settings.GetLanguage()` and map all five languages (or fall back to English).

### 🔴 W-09 — A Feed error looks like an empty feed and wipes the offline cache
*Still open (rescan 2026-12-20):* `GetFeedAsync` (`SocialWorkoutsService.cs:53`) still returns `[]` on failure and still has no `EnsureValidTokenAsync`.
On any non-2xx response, `GetFeedAsync` (`SocialWorkoutsService.cs:60`) returns `[]` instead of throwing. `Refresh` then clears the feed, shows "No shared workouts yet", and **overwrites the cache with nothing** (`SocialWorkoutsPageViewModel.cs:111`). The request also sends `AuthToken` without `EnsureValidTokenAsync`, so an expired token can lead to a 401 that shows up as an empty feed.

### 🟠 W-10 — Skip on the last pending exercise finishes the workout
*Still open (rescan 2026-12-20):* There is now a **Finish** button that ends the whole workout (with confirmation). But skipping the last pending exercise still calls `FinishAndSave` (`TrainingImplementPage.xaml.cs:721`), so skipping everything still saves and shares an empty workout, and Skip still toggles.
`SkipButtonClicked` (:699-708) runs `FinishAndSave` right away (confetti, save, share) when the skipped exercise was the last one left. Skip everything and you get an **empty history entry**, shared to the feed. Also, Skip toggles: pressing it again on a skipped step un-skips it, and nothing on screen shows that.

### 🟠 W-11 — Changes made during a workout overwrite the training template, even after Cancel
*Still open (rescan 2026-12-20):* Unchanged: added exercises are saved at once (:687), `SaveChangedExercises` (:576) writes the session into the template.
- Exercises added mid-workout are written to the training at once (`TrainingImplementPage.xaml.cs:675`) and stay there after **Cancel**.
- On finish, `SaveChangedExercises` (:459) writes the weights and reps from the session into the template, including skipped exercises. That may be intended ("next time starts from last time"), but no screen tells the user.

### 🟠 W-12 — Duplicated trainings share supersets with the original
*Still open (rescan 2026-12-20):* Unchanged: `TrainingExerciseMapper.ToNewEntity` keeps `SuperSetId`; `CopiedString` is still `_Copy`.
`DuplicateSelectedTraining` (`TrainingsPageViewModel.cs:461`) copies `SuperSetId` as is. The copy points at the original training's `SuperSetEntity` rows. When the original is deleted, `DeleteSuperSetsByTrainingId` removes those rows, and the copy is left with dangling superset ids. The copy is also named `"<title>_Copy"` (`CopiedString = "_Copy"`).

### ✅ W-13 — Rest timer drifts and beeps 10 times
*Fixed (rescan 2026-12-20):* Rest is now `Services/RestTimer.cs`, which counts by end time, so it survives suspension. The sound is gone on purpose (no ringtone, no vibration).
- The rest countdown subtracts 1 s per dispatcher tick (:300), so it stops or slows when the app is in the background. Elapsed time uses the wall clock, so the two disagree.
- `PlaySound()` (:304) fires the notification ringtone **every second for the last 10 s**.
- iOS has no sound at all (Android-only `#if`), and no vibration on either platform.

### 🟠 W-14 — Switching kg ↔ lbs relabels numbers without converting them
*Still open (rescan 2026-12-20):* Unchanged (`SettingsPage.xaml.cs:129`).
`SettingsPage.MeasureWeightPicker_Changed` (:115) only changes the setting, so "80 kg" becomes "80 lbs" across history, Progress and Body. `App.MeasureOfWeight` is read once at startup, so some screens keep the old unit until restart. Waist and hips have **no unit** at all (cm or in?).

### 🟠 W-15 — Body tracker ignores some entries and has no way to fix mistakes
*Still open (rescan 2026-12-20):* Unchanged (`WeightViewAndSetPageViewModel.cs:108`, :127).
`SaveCurrentValue` (`WeightViewAndSetPageViewModel.cs:108`) silently ignores a value equal to the last entry, so you can't log "same weight today", and nothing tells you why. A wrong entry can't be edited or deleted. If you're offline, `PostActionAsync` (:127) runs after the "Saved" toast and isn't wrapped, so a network exception can surface from the command.

### 🟡 W-16 — Smaller wrong things
*Progress (rescan 2026-12-20):* Partly: blog content now has its own 10 s timeout (uncommitted). Still open: 2 s for the rest, unescaped video URL, image sync on every launch, hard-coded version (`"1.3.5"` vs csproj `1.3.5.6`), tokens in `Preferences`, the `"confirm"` check, the Settings toggle that PUTs on appear, logout without confirmation.
- `DataService` timeout is **2 seconds** for everything (:30). On mobile data, blogs and videos often fail.
- `GetVideosAsync` puts the raw exercise name in the URL path (:104), so a name with `/` or `?` breaks the request.
- The startup image sync downloads all 179 exercise images over HTTP on **every launch** (`App.xaml.cs:110`), with no cache headers. That costs a lot of mobile data.
- Settings shows the hard-coded `ConstantKeys.Version = "1.3.5"`; the csproj has `1.3.5.1`. Use `AppInfo.VersionString`.
- Auth tokens live in `Preferences` in plain text, not in `SecureStorage`.
- Login errors are raw server text, in English and not localized (`AuthService.ExtractErrorMessage`). "Needs confirmation" is detected by searching the message for the substring `"confirm"` (:75).
- `OnAppearing` in Settings sets the switch from the server value (:46). That fires `Toggled`, which PUTs the same value straight back.
- Logout has no confirmation and keeps `ShareCompletedWorkouts` / `Nickname` from the old account. After logout, sharing silently goes on as Anonymous.

---

## 2. Confusing: UX and wording

### 🟠 C-01 — Workout screen controls are unlabeled icons
*Progress (rescan 2026-12-20):* The top bar has ✕ (with a screen-reader description), the elapsed time and a **Finish** button that ends the whole workout. Skip and Finish exercise are 52 pt. Still open: Skip and Finish exercise have no text or `SemanticProperties.Description`, and their tooltips still have the title "Execution".
Cancel (red ✕), Skip (grey) and Finish (green **save** icon) are 40×40 icon buttons with no text and no `SemanticProperties.Description`, below the 44/48 pt touch-target minimum. "Finish" really means *finish this exercise*, not the workout, and the save icon suggests "save workout". The tooltips are the only explanation and show once. There is no way to **end a workout early** short of skipping every exercise.

### ✅ C-02 — The "Execution ⟷ Rest" switch
*Fixed (rescan 2026-12-20):* The switch is gone: a **Rest** button starts a rest, and rest also starts by itself after a set. Only the tooltip titles still say "Execution" (see C-01).
The left label is the string `Execution` (also used as the title of all three tooltips). Users read it as "exercise technique", not "working". A switch that starts a countdown also reads less clearly than a "Start rest" button.

### 🟠 C-03 — "AI plan" isn't AI
*Still open (rescan 2026-12-20):* Still "AI plan" (`AiPlanString`).
The button on `TrainingsPage.xaml:197` says **AI plan**. `WorkoutQuestinariumService` builds the plan locally from rules, with no model or API call. That misleads users and is risky in store review. Call it "Plan wizard" or "Personal plan".

### 🟠 C-04 — Hidden navigation and odd tab names
*Still open (rescan 2026-12-20):* Tabs unchanged.
- Tabs: Workouts · **Body** · News · **Feed** · **Account**. "Body" and "Feed" are unclear on their own. "Account" opens a page titled **Settings**, which also holds Statistics.
- **Progress** (the most motivating feature) is three levels deep: Account → an icon-only "Achievements" toolbar button → Progress card.
- History sits behind a link on the Workouts page; Statistics sits on the Account tab.

### 🟠 C-05 — Popups before and after every workout
*Still open (rescan 2026-12-20):* Still on by default (`Settings.IsShowAdvicesOnImplementing`), no "don't show again".
With "Show warm-up and cool-down tips" **on by default**, every workout opens and closes with a long, identical text popup. It's useful once and then gets in the way. Show it once, or add "Don't show again".

### 🟠 C-06 — Language change
*Still open (rescan 2026-12-20):* Unchanged.
After a language change the toast says "Changes will be accepted after restart application". Some text switches at once (`LocalizationResourceManager`), but all `x:Static` text stays, so the UI shows **two languages** until restart. CLAUDE.md says the change "triggers app restart", but the app never restarts itself.

### 🟠 C-07 — Forgot password: link or new password?
*Still open (rescan 2026-12-20):* Unchanged: "a new password" vs "Send reset link".
The prompt says "we'll send you a **new password**", but the button says "Send reset **link**" (`ForgotPasswordPage.xaml:20,33`). Pick one. Emailing a plain-text new password is also a security smell.

### ✅ C-08 — Exercise type checkboxes
*Fixed (rescan 2026-12-20):* The three types are now radio buttons (`ExerciseItemPage.xaml:138`).
In `ExerciseItemPage`, *Reps*, *Reps+Weight* and *Time* are independent checkboxes, so you can tick more than one or none. The app treats type as one value. Use radio buttons or a segmented control.

### 🟠 C-09 — Deleting an exercise
*Progress (rescan 2026-12-20):* CLAUDE.md now describes the real behaviour. The confirmation button still says "Ok", not "Delete".
CLAUDE.md says "Deletes are blocked if the exercise is used in any training". In fact the code lists the trainings and then **removes the exercise from all of them** after an "Ok/Cancel" prompt (`ExerciseItemPage.xaml.cs:115`). The button should say "Delete" (destructive), not "Ok". The docs should match whichever behaviour you keep.

### 🟡 C-10 — Wording (English resx)
*Progress (rescan 2026-12-20):* Only `SupersetInvalidMessage` was fixed (W-07). The rest of the table, the hard-coded `Donate` text and the unused `LogInToViewFeedString` are unchanged.
| Key | Current | Suggest |
|---|---|---|
| `ChangesAcceptAfterReboot` | Changes will be accepted after restart application | Restart the app to apply changes |
| `GroupingEnterNameofGroup` | Enter group\`s name | Enter group name |
| `ReturnToTrainingMessage` | You have not implemented a workout for a long time… | You haven't worked out in a while… |
| `NoExercisesNeedAddNewString` | No exercises. You should add exercise. | No exercises yet. Add some to start. |
| `NoTrainingsNeedAddNewString` | No workouts. You should add workout. | No workouts yet |
| `MarkTheRequiredExercisesAndPressFormat` | Checkmark the required exercises and press {0} | Select exercises, then tap {0} |
| `PreparedHomeString` | Without Inventory | No equipment |
| `PreparedBackReady` | Strong and embossed back | Strong, defined back |
| `MeasureWeight` | Measure of weight (kg/lbs) | Weight unit |
| `ScreenOnWhenImplementing` | The screen should be turned on when doing a workout | Keep screen on during workouts |
| `CopiedString` | _Copy | " (copy)" |
| `SupersetInvalidMessage` | …you need more than 2 exercises | Select at least 2 exercises |
| `WaistHipMessage` | Index value = {0:0.00}._Read more? | (stray `_`, odd phrasing) |
| `ThreeMounthString`, `OneMounthString` | key typos (Mounth) | rename keys |
| `Donate` button | hard-coded English | add a resx string |

`LogInToViewFeedString` is defined and translated but never used.
Untranslated values: `de`: Filter, Name, SuperSet, Fitness, Feed; `es`/`pt`: Cardio, Fitness, Feed, (`pt`) Volume. Most of these are fine as loanwords; check "Feed" for each language.

---

## 3. Unclear: docs vs. code

*Still open (rescan 2026-12-20):* none of these changed. CLAUDE.md still has no section for the Feed, Login, Register and Forgot password pages, and Login / Register / Forgot are still singletons.

- **CLAUDE.md is missing pages:** `SocialWorkoutsPage`, `SocialWorkoutDetailPage`, `LoginPage`, `RegisterPage`, `ForgotPasswordPage`, plus the services `AuthService`, `UserSettingsService` and `SocialWorkoutsService`. The tab bar (5 tabs, including Feed and Account) isn't described, and the key-dependency table doesn't mention auth.
- CLAUDE.md describes `SettingsPage` as "Toolbar button navigates to StatisticsPage", but leaves out the account, nickname and sharing sections.
- CLAUDE.md and the code disagree on exercise delete (C-09) and the language-change restart (C-06).
- `Settings.Token` is the **FCM push token** and `Settings.AuthToken` is the login token. The names invite mix-ups: `PostActionAsync(Settings.Token, …)` reads as if it were auth.
- `WorkoutQuestinarium` spelling (questionnaire) runs through page, VM, service and JSON names. It's fine to keep, but worth a note in CLAUDE.md so nobody "fixes" half of it.
- Lifetimes in `MauiProgram`: Login, Register and Forgot pages are **singletons**, so the email and error text stay filled in the next time the page opens. Progress pages are transient. There's no rule written down for which to use.

---

## Suggested order
1. W-01, W-03 — silent corruption or loss of the user's own data.
2. W-02 — privacy default.
3. W-04, W-05, W-06 — lost workouts and backups.
4. W-07, W-08, W-09 — one-line fixes with visible effect.
5. C-01, C-03, C-04 — biggest UX confusion.
6. Docs sync (section 3), then the rest.
