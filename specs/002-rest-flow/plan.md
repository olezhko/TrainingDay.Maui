# Plan 002 — Rest / Execution Flow

| | |
|---|---|
| **Spec** | [spec.md](spec.md) (Draft v4; Q1–Q4 taken at their proposed defaults) |
| **Created** | 2026-12-15 |
| **Scope** | TrainingDay-Maui only · no database change · no new packages |
| **Next step** | `tasks.md`, or implementation in the order of §9 |

---

## 1. Design in short

```
TrainingImplementPage ──asks──► RestRules ──► RestNextUp? (null = no rest)
        │
        ├──Start(duration, text)──► RestOverlay (control) ──uses──► RestTimer (end timestamp)
        │                                  │
        │◄──────────── RestEnded ──────────┘
```

| Decision | Why |
|---|---|
| In-page overlay, not a toolkit popup | Opening a modal page per set would re-run the page's lifecycle handlers (spec §9). |
| Overlay is a **sibling** of `MainGrid`, not a child | `TooltipControlContainer` hides and restores all its own children. |
| Rules are static functions without UI | Testable without a device; the page stays a thin caller. |
| End time from the wall clock (`TimeProvider.GetUtcNow`) | Android's monotonic clock stops in deep sleep. Accepted downside: changing the phone's clock during a rest shifts that rest. |
| The "next exercise / round done" rule moves out of `SuperSetControl` | One rule for the card switch and for the rest. |

## 2. New files

### `Services/RestTimer.cs`
Plain class; takes a `TimeProvider` (default `TimeProvider.System`) and has no dispatcher, so it never
raises events by itself. The caller polls it.

```csharp
public sealed class RestTimer(TimeProvider timeProvider)
{
    public static readonly TimeSpan MaxRemaining = new(0, 59, 59);

    public bool IsRunning { get; }
    public TimeSpan Remaining { get; }   // never negative
    public double Progress { get; }      // 1 → 0, for the ring

    public bool Start(TimeSpan duration);  // false when already running or duration <= 0
    public void Adjust(TimeSpan delta);    // moves the end; remaining is capped at MaxRemaining
    public void Stop();
}
```

- `Adjust` changes the total by the same amount, so the ring doesn't jump past full.
- −15 s with 15 s or less left is handled by the overlay as "finished by the user".
- The display rounds **up** to whole seconds: 1:45 shows first, and 0:00 only at the real end.

### `ViewModels/SuperSetNavigator.cs`
`FindNextWithUnfinishedSets`, moved out of `SuperSetControl`. It returns a record, or null when all sets
are done:

```csharp
public sealed record SuperSetNext(ImplementTrainingExerciseViewModel Exercise, bool IsNewRound);
```

`IsNewRound` is the existing condition `nextIndex <= currentIndex`.

### `ViewModels/RestRules.cs`

```csharp
public sealed record RestNextUp(string ExerciseName, int? SetNumber);

public static class RestRules
{
    // R1–R5
    public static RestNextUp? AfterSetFinished(steps, int stepIndex, ImplementTrainingExerciseViewModel exercise);

    // R6–R7; called after the step was marked as finished
    public static RestNextUp? AfterExerciseFinished(steps, int finishedStepIndex);

    // Used by both rules and by the page's navigation
    public static int FindFirstPendingStep(steps, int? excludedIndex = null);
}
```

`steps` is `IReadOnlyList<SuperSetViewModel<ImplementTrainingExerciseViewModel>>`.

**`AfterSetFinished`**
1. The exercise is finished or skipped already → `null`. This covers ticking sets afterwards in an
   exercise the user already closed; the spec doesn't mention it.
2. `SuperSetNavigator` finds a next exercise:
   - same round → `null` (R2);
   - new round, or a single exercise with sets left → its name and `FirstUnfinishedSetNumber` (R1, R3).
3. Nothing left in this step: first pending step **other than this one** → its names (R4), otherwise
   `null` (R5).

**`AfterExerciseFinished`**
1. Any set in the step was ticked → `null` (R7).
2. First pending step → its names (R6), otherwise `null`.

Superset names are joined with `" - "`, as in the workout notification. R8 and R9 need no rule: nothing
calls these methods for them.

### `Controls/RestOverlay.xaml(.cs)`
A `ContentView` filling the page: dimmed background, centred card using the `PopupLayout` style.

- **Content:** title, ring with time, next-up text (`MaxLines=2`, tail truncation), −15/+15 in
  `SecondActionButton` style, and **Finish rest** in `ActionButton` style.
- **Ring:** a `GraphicsView` with a small `IDrawable`. The time label sits on top at 80 pt, with font
  auto-scaling off and a smaller size when the card is narrower than the text needs. Other texts scale
  normally, and the card scrolls if it's too high.
- **API:** `bool Start(TimeSpan duration, string nextUpText)`, `void Stop()`, `bool IsRunning`,
  `string RemainingText`, `event EventHandler RestEnded`.
- **Ticking:** its own `IDispatcherTimer` at 250 ms, running only during a rest.
- **Single exit:** time-up, button and `Stop()` all go through one method that returns immediately if
  no rest is running. That gives exactly one end per rest. `Stop()` raises no event.
- **Accessibility:** `SemanticScreenReader.Announce` at start and end only. The ticking label isn't a
  live region. While visible, the page content behind it is removed from the accessibility tree.

## 3. Changed files

### `Views/TrainingImplementPage.xaml`

```
Grid
├── TooltipControlContainer MainGrid   rows: Auto, *, Auto · 4 columns
│   ├── row 0  total time + add-exercise button
│   ├── row 1  StepProgressBar
│   ├── row 2  Cancel / Skip / Rest / Finish
│   └── tooltips: Cancel, Skip, Finish, Rest (new, last)
└── RestOverlay (IsVisible=False)
```

- `RestButton` uses the same round 40×40 style as its neighbours, in the main (orange) color, with the new
  `Resources/Images/rest.svg` (hourglass).
- It must be a **direct child** of `MainGrid`, because the tooltip container hides and shows only its direct
  children. The tooltip is attached to it, with `Position="TopLeft"` like the other buttons.
- The removed header panel leaves 3 rows; there are now 4 columns. Adjust the spans, including the
  confetti spans in code.

### `Views/TrainingImplementPage.xaml.cs`

**Remove:** `RestOrDoSwitch_Toggled`, `restSeconds`, `isStartRest`, `PlaySound`, the rest part of
`Timer_Tick`, and all `RestPicker` code (the picker moves to `SettingsPage`).

**Add:**

| Trigger | Action |
|---|---|
| `SetFinished` (subscribed in `TrackExercise`) | If automatic rest is on: compute `AfterSetFinished`, wait 350 ms, then start if the set is still ticked |
| Finish tapped, workout continues | After `NextElement`: `AfterExerciseFinished`, then start |
| Skip tapped | Discard a waiting start |
| **Rest** button | Start; next-up text comes from the current exercise's first unfinished set, otherwise the next pending step |
| `RestEnded` | Make the workout page usable again |
| Finish/cancel workout, `OnNavigatedFrom`, error path | `StopRest()`: discard a waiting start and stop the overlay |

- All starts go through one `TryStartRest`. It refuses when the workout is ending (`!enabledTimer`), a
  rest is running, tooltips are showing, the page isn't visible, or the duration is 0.
- A fast **Finish** within the 350 ms after the last set keeps the waiting rest. The next-up text is
  still right, because it already points at the next exercise. R7 makes sure there's no second one.
- `WatchWindow`: take the window from the Shell when the page's own `Window` is null. On Android it was
  null in `OnAppearing`, so the existing save when the app goes to the background never ran.
- `FirstIndexIsNotFinished` uses `RestRules.FindFirstPendingStep`, so the text and the navigation can't
  disagree. Keep its current result (item count) when nothing is pending.
- `UpdateNotifyTimer`: during a rest the message is the remaining rest time.

### `Controls/SuperSetControl.xaml.cs`
Use `SuperSetNavigator`. No change in behaviour; it keeps its own 350 ms card switch.

### `Controls/TimerPicker.xaml.cs` — existing bug to fix
The picker changes a private `value` field that isn't updated from `Value`. With 2:00 shown, choosing
30 seconds gives 0:30 instead of 2:30. This becomes permanent once the duration is saved. Build the new
value from `Value`, and ignore `SelectedIndex == -1`. `IsTimerDisabled` is unused afterwards; remove it.

### Tooltips
- `ToolTipManager.cs`: add `ToolTipWorkingRest` at the **end** of the enum (index 11 of 32 bits), plus
  its property.
- `TooltipControlContainer.cs`: add `bool IsShowingToolTips`, true until the last tooltip is closed.
  `TryStartRest` uses it, because the highlighted panel can be tapped.
- `OnAppearing`: call `ToolTipCancelImplementingTraining.Show()` only on the first appearance. Today it
  comes back after adding an exercise if the user only skipped it.
- If Cancel was dismissed earlier, `Show()` does nothing, but the first active tooltip is visible by
  default, as on `TrainingExercisesPage`. Check the update case on a device (§8).

### Settings
- `Services/Settings.cs`: `RestSeconds` (int, 120) and `IsAutoRestEnabled` (bool, true).
- `SettingsPage`: a switch with a hint, in the same pattern as "keep screen on", and below it the
  `TimerPicker` for the rest time, saved when its value changes.

## 4. Strings

Add each to the 5 `.resx` files and to `AppResources.Designer.cs`. `Rest` already exists.

| Key | English |
|---|---|
| `FinishRest` | Finish rest |
| `RestNextSetFormat` | Next: {0}, set {1} |
| `RestNextExerciseFormat` | Next: {0} |
| `RestAddSecondsFormat` / `RestSubtractSecondsFormat` | +{0} s / −{0} s |
| `RestAddSecondsDescription` / `RestSubtractSecondsDescription` | Add {0} seconds / Remove {0} seconds |
| `RestFinishedAnnouncement` | Rest is over |
| `RestNotificationFormat` | Rest {0} |
| `AutoRest` | Start rest automatically |
| `AutoRestTip` | Opens the rest timer when you finish a set |
| `RestDuration` | Rest time |
| `ToolTipRest` | Text from spec US-9 |

## 5. Spec coverage

| Story | Where |
|---|---|
| US-1 | `RestRules`, `SuperSetNavigator`, page triggers |
| US-2 | `RestOverlay`, `RestTimer` |
| US-3 | `RestNextUp` + strings |
| US-4 | `PlaySound` removed; `RestOverlay` closes silently |
| US-5, US-6 | `RestButton` in the bottom bar, `rest.svg`, `TimerPicker` on `SettingsPage`, `Settings.RestSeconds` |
| US-7 | `Settings.IsAutoRestEnabled`, `SettingsPage` |
| US-8 | Wall-clock end, `UpdateNotifyTimer`, `StopRest` |
| US-9 | Tooltip changes |

## 6. Unit tests (`TrainingDay.Maui.Tests`)

- **`Services/RestTimerTests`** with a small fake `TimeProvider`: start, end, refused second start,
  zero duration, ±15 s, the 59:59 cap, a jump past the end, stop.
- **`ViewModels/RestRulesTests`**: R1–R7; supersets with unequal set counts and with a timed exercise;
  skipped and finished steps; a pending step *before* the current one; next-up values.
- `SuperSetNavigator` has no test file of its own: `RestRulesTests` covers it through the superset cases.
- **`Extensions/ToolTipsTests`**: pins the numeric values of the `Tooltips` enum, so reordering fails a
  test. Reading real flags needs `Preferences`, so that part is checked on a device.

`RestRules` returns data, not localized text, so the tests don't depend on the culture.

## 7. Risks

| Risk | Handling |
|---|---|
| Time-up and button tap at the same moment | Single exit method in `RestOverlay` |
| Android stops or slows the timer in the background | Correct time on return. There are no alerts (US-4). |
| Tooltip text too long in German or Russian, or with large fonts | Check on a small screen; shorten the translation first |
| Page content still reachable by screen reader behind the overlay | Test with TalkBack and VoiceOver |
| After an app kill, ticks are lost (`IsFinished` isn't saved; existing behaviour) | **Finish** on a restored exercise may start a rest (R6) although sets were ticked before. Accepted: one extra tap. |

## 8. Device checks

The list in spec §6, with these in particular:

1. Tooltips with `ToolTipsState` = 0; only the old workout flags set; a mix; all set.
2. Rest running → background → back before and after the end.
3. Finish rest tapped at 0:00.
4. Add an exercise mid-workout, then tick its sets.
5. Last exercise: no rest, confetti and records popup as before.
6. Automatic rest off: the **Rest** button still works, and supersets still switch.

## 9. Order of work

| Step | Content | Result |
|---|---|---|
| 0 | Build and run the existing tests | Known baseline |
| 1 | `RestTimer`, `SuperSetNavigator` (+ `SuperSetControl`), `RestRules`, tests | Logic proven, app unchanged |
| 2 | `Settings`, strings, `TimerPicker` fix | Groundwork |
| 3 | `RestOverlay` | UI ready |
| 4 | Page layout, triggers, removal of the old switch, notification | New flow works |
| 5 | Settings switch, tooltip | Feature complete |
| 6 | `README.md` (features, release notes), `CLAUDE.md` (`TrainingImplementPage`, `SettingsPage`) | Docs match |
| 7 | Full test run and device checks on Android and iOS | Ready for release |

Steps 1–3 don't change what the user sees, except for the picker fix.
