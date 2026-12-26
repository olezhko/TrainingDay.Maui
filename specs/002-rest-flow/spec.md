# Spec 002 — Rest / Execution Flow

| | |
|---|---|
| **Status** | Draft v4 — implemented, not released |
| **Created** | 2026-12-15 · v2 same day: onboarding tooltip added (US-9) · v3: no sound or vibration at the end of a rest (US-4) · v4: Rest is an icon button in the bottom bar, the duration moves to Settings (US-5, US-6) · v5 (2026-12-25): a beep counts down the last 5 seconds on both platforms (can be turned off in Settings), replacing the "no sound" part of US-4 |
| **Repos affected** | TrainingDay-Maui (app) only |
| **Next step** | [plan.md](plan.md) is written, using the proposed defaults in §8 → `tasks.md` |

> This document describes **what** and **why**. Technical design belongs in `plan.md`; facts and
> constraints found in the current code are collected in §9.
> Open questions (§8) each have a proposed default, which the rest of this spec assumes.

---

## 1. Problem

During a workout the user alternates between doing a set and resting, but the app treats these as two
unrelated things:

- Rest starts only by a small Execution/Rest switch. Ticking a set as done doesn't start it, even
  though supersets already tell the user "Round done · rest".
- The countdown is small header text, hard to read from a distance.
- The countdown loses one second per timer tick, so it falls behind when the app is suspended.
- The rest duration goes back to 2:00 at the start of every workout.
- In the last 10 seconds Android plays the notification sound every second; iOS plays nothing.

## 2. Key idea

**Finishing a set starts the rest.** A popup over the workout page shows a large countdown and what
comes next. It closes by itself when time is up, or earlier with one tap on **Finish rest**.

## 3. Goals / non-goals

**Goals**
1. In the normal case the user starts a rest with no extra tap: ticking the set is enough.
2. The remaining time is readable from about 2 metres away.
3. The countdown is correct after the app was in the background.
4. Users who don't want automatic rest can turn it off and still start a rest manually.

**Non-goals**
- Rest duration per exercise or per set (needs a database change).
- Any "rest is over" alert: no sound, vibration or notification, in the foreground or background (US-4).
- Recording rest times in history or statistics.
- Continuing a rest after the app was killed.

---

## 4. User stories & acceptance criteria

**US-1 Rest starts automatically**
As a user, I want the rest to start when I finish a set, so I don't have to operate a timer.

With automatic rest on:

| # | Situation | Rest starts? |
|---|---|---|
| R1 | Set ticked, single exercise | Yes |
| R2 | Set ticked in a superset, round not finished | No; the app moves to the next exercise as today |
| R3 | Set ticked in a superset, round finished | Yes |
| R4 | Last set of an exercise or superset ticked, other exercises still to do | Yes |
| R5 | Last set ticked and no other exercise is left to do | No |
| R6 | **Finish** tapped, no set was ticked (includes timed exercises), other exercises still to do | Yes |
| R7 | **Finish** tapped, at least one set was ticked | No; the user already rested after the set |
| R8 | **Skip** tapped | No |
| R9 | A set is unticked, added or removed | No |

- "Round finished" means the next exercise with unfinished sets is the same one or an earlier one in
  the superset. This is the same rule that shows "Round done" today.
- "Still to do" means not finished and not skipped.
- The popup opens after a short delay (about 350 ms), so the user sees the set turn green. If the set
  is unticked within that time, no rest starts.
- Restoring an unfinished workout never starts a rest.

**US-2 Rest popup**
As a user, I want to see the remaining time at a glance.

- The popup covers the workout page with a dimmed background and shows, from top to bottom:
  1. the title "Rest";
  2. the remaining time as `m:ss`, the largest element on screen (at least 80 pt, shrinking only if it
     doesn't fit), with a progress ring around it;
  3. what comes next (US-3);
  4. **−15 s** and **+15 s** buttons;
  5. a large **Finish rest** button.
- The time turns red for the last 3 seconds.
- **Finish rest** closes the popup immediately.
- At 0:00 the popup closes by itself (US-4).
- **−15 s** with 15 seconds or less left ends the rest like **Finish rest**. **+15 s** has an upper
  limit of 59:59 remaining.
- −15 s / +15 s change only the current rest, not the saved duration.
- Tapping outside the popup or pressing Android Back does nothing, so a rest can't be closed by
  accident. The workout page behind it can't be operated.
- Only one rest runs at a time.
- The total workout time keeps running during a rest.

**US-3 What comes next**
As a user, I want to know what to prepare while I rest.

- More sets in the current exercise: "Next: *exercise*, set *N*".
- Superset round finished: the exercise and set that start the next round.
- Nothing left in the current exercise or superset: the name of the next exercise still to do, or for
  a superset the names of its exercises.
- The text takes at most two lines and is cut with "…" if longer.

**US-4 Quiet end of rest**
As a user, I want the rest to end without noise.

- When the time runs out, the popup closes by itself. There is no sound and no vibration, on Android or
  iOS. The old sound in the last 10 seconds is removed.
- The red time in the last 3 seconds (US-2) is the only sign that the rest is about to end.

**US-5 Start a rest manually**
- The Execution/Rest switch is removed from the page header. A round **Rest** icon button (hourglass)
  joins the bottom bar: Cancel, Skip, **Rest**, Finish. It opens the popup with the saved duration and
  works whether automatic rest is on or off.
- The bottom bar is within thumb reach and always visible, and the header keeps more room for the
  exercise. The button stays visible for finished exercises, where Skip and Finish are hidden.
- If a timed exercise is being measured, its time keeps running during a manual rest.

**US-6 Rest duration**
- The duration is set in Settings with a minutes/seconds picker (**Rest time**), below the automatic rest
  switch. During a rest, ±15 s changes the current one.
- The chosen duration is saved and used for every later rest, including in later workouts. The default
  is 2:00.
- With a duration of 0:00, no rest starts, neither automatically nor manually.

**US-7 Turn automatic rest off**
- Settings gets a **Start rest automatically** switch with a short explanation, **on** by default.
- When it's off, R1–R9 never start a rest. Supersets still move between exercises as today.

**US-8 Background and interruption**
- After returning from the background, the popup shows the correct remaining time.
- If the rest ended in the background, the popup is closed on return, with no further
  action needed.
- While a rest is running, the Android workout notification shows the remaining rest time instead of
  the total workout time.
- If the workout page is closed for any reason, the rest stops.

**US-9 Onboarding tooltip**
As a user, I want a short explanation of the new flow, so the first automatic rest doesn't surprise me.

- A tooltip pointing at the **Rest** button joins the existing tooltips on the workout page
  (Cancel → Skip → Finish → **Rest**), with the same look and the same **Skip** / **Got it** buttons.
- Title: "Rest". Text (English):
  > Tick a set and your rest starts automatically (in a superset, after the full round). The timer
  > shows the time left and what's next. Tap Finish rest to continue sooner, or use this button to rest
  > at any time. Change the rest time or turn off automatic rest in Settings.
- **New users** see it as the last tooltip of the sequence.
- **Existing users** who already dismissed the other tooltips see only this one, the first time they open
  a workout after the update. Tooltips dismissed earlier don't come back.
- **Got it** hides it for good. **Skip** hides it until the next workout, like the other tooltips.
- It appears only when the workout page is opened, never during a rest or again after one. No rest can
  start while tooltips are shown.
- The whole text is readable on small screens and with large system fonts, in all 5 languages.

---

## 5. Non-functional requirements

- **NF-1 Accuracy:** the remaining time is calculated from the rest's end time, not by counting ticks.
  It is at most 1 second off, including after suspension.
- **NF-2 Workout safety:** a rest never finishes, cancels, saves or resets the workout. A failure in
  the rest flow never blocks the workout.
- **NF-3 Existing data:** no database change. Unfinished workouts saved by the previous version can
  still be restored.
- **NF-4 Layering:** timer and rest rules don't depend on UI types (see `CLAUDE.md`), so they can be
  tested without a device.
- **NF-5 Accessibility:** buttons are at least 44 pt high and have screen reader descriptions. The
  screen reader announces the start and end of a rest, not every second. The popup works in light and
  dark themes and stays usable on small screens and with large system fonts.
- **NF-6 Localization:** all new strings are added in en/ru/de/es/pt.
- **NF-7 Documentation:** `README.md` and `CLAUDE.md` are updated in the same change.

## 6. Verification

**Unit tests**
- Rules R1–R9, including supersets with different set counts and with timed exercises.
- The "what comes next" result for each case in US-3.
- Tooltip state: the new flag is off for existing users, and setting it leaves the other flags unchanged.
- Timer: normal end, early finish, ±15 s and its limits, a jump in time (suspension), a second start
  while running, and stop.

**On a device (Android and iOS)**
- A full workout with a single exercise, a superset and a timed exercise.
- Background and return, both during a rest and after it should have ended.
- Finish rest tapped right as the time runs out.
- Cancelling and finishing a workout after several rests; restoring a workout after the app was killed
  during a rest.
- Tooltips: a new install (all four in order), an update with the old ones dismissed (only the new one),
  an update with some dismissed, and all dismissed (page fully visible and usable).
- Light and dark theme, small screen, large system font.

## 7. Delivery

One release: US-1 to US-9 belong together, because the header switch can only be removed once the
popup and the manual button exist.

## 8. Open questions

| # | Question | Proposed default |
|---|---|---|
| Q1 | Should automatic rest be on for existing users after the update? | Yes, with the Settings switch to turn it off. |
| Q2 | Is one duration enough for rests between sets and between exercises? | Yes in v1. A second setting can be added later without changing the flow. |
| Q3 | Should the user get an alert when the rest ends while the phone is locked? | **Decided: no.** No alerts at all, locked or not (US-4). |
| Q4 | Should the popup have a minimise option, to edit reps or weight of the finished set while resting? | Not in v1. The user taps **Finish rest**, edits, and can start a new rest with the **Rest** button. |

## 9. Current-state notes (for planning)

- The flow lives in `Views/TrainingImplementPage.xaml(.cs)`: `RestOrDoSwitch`, `RestPicker`,
  `isStartRest`, `restSeconds`, the countdown in `Timer_Tick`, and `PlaySound` (Android only).
- `ImplementTrainingExerciseViewModel.SetFinished` is raised when a set is ticked. The page already
  hooks every exercise, including ones added mid-workout, in `TrackExercise`.
- `SuperSetControl.OnSetFinished` decides between "next up" and "round done" and switches the card
  after `AutoAdvanceDelay` (350 ms). The round rule should be shared, not copied.
- After its last set is ticked, an exercise still counts as not finished until **Finish** is tapped.
  R4/R5 and US-3 therefore have to look at the *other* steps (`HasPendingExercise`).
- **Popup type — recommended: an overlay inside the page, not a CommunityToolkit popup.** Toolkit popups
  are modal pages, so opening one per set can re-run `OnAppearing` (which shows the tooltip again) and
  trigger `OnNavigatedFrom`, which clears the unfinished workout for some navigation types. Closing one
  twice also throws, which is a risk when the timer and the button close it at the same moment. The
  page already ignores Android Back.
- Tooltips: `ToolTipControl` inside `TooltipControlContainer`, with dismissed state as bits of
  `Settings.ToolTipsState`, indexed by the `Tooltips` enum. The new value must be added **at the end** of
  the enum, otherwise existing users' dismissed flags shift.
- `OnAppearing` calls `Show()` on the Cancel tooltip every time, so a skipped one comes back after adding an
  exercise. If Cancel was dismissed, `Show()` does nothing, and the first active tooltip should be visible
  by default. Existing users (US-9) depend on this, so it needs a device check.
- The container hides and shows only its direct children, so the Rest tooltip has to be attached to one.
- The container also hides and restores its other children, so the rest overlay must not be caught by that.
- Settings are stored in `Services/Settings.cs` (`Preferences`).
- `AppResources.Designer.cs` is maintained by hand. `Rest` and `SuperSetNextUp` already exist;
  `SuperSetNextUp` uses the superset letter, so US-3 needs its own string.
