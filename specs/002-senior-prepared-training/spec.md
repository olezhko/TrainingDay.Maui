# Spec 002 — Prepared Training for Older Adults (60+)

| | |
|---|---|
| **Status** | Approved v1.1 — proposed answers to Q1–Q7 accepted 2026-12-12 |
| **Created** | 2026-12-12 |
| **Repos affected** | TrainingDay-Maui (template, strings, card image); TrainingDay-Core / Common (new library exercises); API server (exercise images) |
| **Next step** | [`plan.md`](plan.md) → `tasks.md` |

> This document describes **what** and **why**, not implementation; that belongs in `plan.md`.
> Items marked **[NEEDS CLARIFICATION]** must be resolved before planning.

---

## 1. Problem

`PreparedTrainingsPage` has 12 templates, all aimed at people who already train: barbells, machines,
jumps, floor work, 3 × default sets. A retired or older user who picks "For beginners" gets a machine
fly, a barbell curl and a bench press. Picking "Morning workout" gets them jump squats.

For older adults the goal is not muscle size. It is staying independent: standing up from a chair,
climbing stairs, keeping balance, avoiding falls. WHO guidelines for 65+ ask for strength work at least
2 days a week, and for *balance* work at least 3 days a week to prevent falls. None of the current
templates trains balance.

## 2. Goals / non-goals

**Goals**
1. An older user can find a template made for them on `PreparedTrainingsPage` and start it in one tap.
2. The template is safe to do alone at home: no equipment except a sturdy chair and a wall, no floor
   work, no jumps.
3. It covers the four areas older adults need: **warm-up / mobility, strength, balance, cool-down / stretching**.
4. Starting values (sets, reps, seconds) suit a deconditioned beginner, not the general 3 × default.
5. Before the first start, the user sees a short safety note.

**Non-goals**: a separate "senior mode" or large-font UI theme, medical screening, rehab programs for
specific conditions (knee replacement, osteoporosis, Parkinson's), a 60+ branch in the AI questionnaire
(possible follow-up, see Q4), automatic progression over weeks.

## 3. Persona

**Galina, 68, retired.** Walks daily, has never been to a gym, mild knee stiffness. Her phone is
set to Russian. Has a chair and a wall, no dumbbells. She wants about 25–30 minutes, 2–3 times a week,
and needs to see clearly how to do each movement.

---

## 4. Can it be built from current exercises?

**Partly. The warm-up can use existing exercises, but the core of the program needs new ones.**

The library (176 exercises, `CodeNum` 1–179) was checked against these safety rules for older adults:
standing or seated only (getting down to the floor and back up is itself a fall risk), no jumping, no
loaded spinal flexion (crunches, forward folds: osteoporosis risk), a support point (chair or wall) for
anything done on one leg.

### 4.1 Existing exercises that fit (reuse)

| CodeNum | Exercise | Role | Note |
|---|---|---|---|
| 90 | Brisk Walking | Warm-up / cardio | Time-based; indoors on the spot is fine |
| 139 | Standing Knee Raises | Warm-up | Hold the chair back if needed |
| 140 | Shoulder Rolls | Mobility | |
| 143 | Alternating Arm Swings Up and Down | Mobility | |
| 116 | Bodyweight Calf Raise | Strength / ankle | Text already says "hands on a wall or a chair" |
| 142 | Leg Raises Backward | Strength (glutes) | Text already allows "a stable surface for balance" |
| 160, 161, 165, 168, 172, 173 | Resistance-band exercises | Strength | Only for a band variant, see Q2 |

### 4.2 Existing exercises that look suitable but are **excluded**

| CodeNum | Exercise | Why not |
|---|---|---|
| 84 | Bodyweight squat | Free squat without a chair. **Chair sit-to-stand** is the safe functional version |
| 108, 105 | Knee / diamond push-up | Floor work. **Wall push-up** gives the same pattern standing |
| 148, 158, 157, 126, 98 | Glute bridge, bird dog, dead bug, plank, side plank | Floor work |
| 99 | Forward Fold | Standing spinal flexion with head down: dizziness, osteoporosis risk |
| 43, 47, 50, 118, 137 | Crunches | Loaded spinal flexion |
| 102, 132–135 | Jump rope, jumping jacks, jumps, burpees | Impact |

### 4.3 What is missing → new library exercises

The library has **no balance exercises, no chair-based exercises and no stretches you can do without
the floor**. These are the core of any program for older adults (e.g. the Otago fall-prevention
program), so they can't be left out. Proposed new exercises (`CodeNum` 180–189):

| CodeNum | Name (en) | Type | Muscles | Tags | Difficulty |
|---|---|---|---|---|---|
| 180 | Chair Sit-to-Stand | Reps | Quadriceps, Buttocks, Thighs | CanDoAtHome | 1 |
| 181 | Wall Push-up | Reps | Chest, Triceps, ShouldersFront | CanDoAtHome | 1 |
| 182 | Seated Marching | Reps | Abdominal, Quadriceps, Cardio | CanDoAtHome | 1 |
| 183 | Seated Knee Extension | Reps | Quadriceps | CanDoAtHome | 1 |
| 184 | Standing Side Leg Raise (with support) | Reps | Buttocks, Thighs | CanDoAtHome | 1 |
| 185 | Toe Raises (with support) | Reps | ShinAnteriorTibialis | CanDoAtHome | 1 |
| 186 | Heel-to-Toe Walk | Time | Caviar, Abdominal | CanDoAtHome | 1 |
| 187 | Single-Leg Stand (with support) | Time | Buttocks, Caviar, Abdominal | CanDoAtHome | 1 |
| 188 | Seated Hamstring Stretch | Time | Thighs, LowerBack | CanDoAtHome, Flexibility | 1 |
| 189 | Standing Calf Stretch at Wall | Time | Caviar | CanDoAtHome, Flexibility | 1 |

Each new exercise is a normal library exercise. It shows up in `ExerciseListPage`, filters and
progress like any other, so younger users get them too (sit-to-stand, wall push-ups and stretches are
useful for anyone).

Each one needs: StartPosition / Execution / Advice text (Advice must include the safety cue, e.g.
"keep one hand on the chair back"), an image, and an `exercise_levels.json` entry.

### 4.4 Fallback

If new exercises can't ship in the same release, a reduced template from §4.1 only (90, 139, 140, 143,
116, 142) is possible. It would have **no balance block and no main leg-strength exercise**, which
leaves out the two things older adults need most. **Not recommended** except as a stopgap.

---

## 5. The template

**Name:** "Active Age 60+" (en) / «Активное долголетие 60+» (ru). Final names in all 5 languages: Q1.
**Duration:** about 25–30 min. **Equipment:** a sturdy chair without wheels and a wall.

| # | Block | Exercise | Default |
|---|---|---|---|
| 1 | Warm-up | 90 Brisk Walking (on the spot) | 3 min |
| 2 | Warm-up | 182 Seated Marching | 1 × 20 |
| 3 | Mobility | 140 Shoulder Rolls | 1 × 10 |
| 4 | Mobility | 143 Arm Swings | 1 × 10 |
| 5 | Strength | 180 Chair Sit-to-Stand | 2 × 8 |
| 6 | Strength | 181 Wall Push-up | 2 × 10 |
| 7 | Strength | 183 Seated Knee Extension | 2 × 10 |
| 8 | Strength | 116 Bodyweight Calf Raise | 2 × 10 |
| 9 | Strength | 184 Standing Side Leg Raise | 2 × 8 (each leg) |
| 10 | Strength | 142 Leg Raises Backward | 2 × 8 (each leg) |
| 11 | Strength | 185 Toe Raises | 2 × 10 |
| 12 | Balance | 186 Heel-to-Toe Walk | 1 min |
| 13 | Balance | 187 Single-Leg Stand | 1 min (20 s per leg, alternate) |
| 14 | Cool-down | 188 Seated Hamstring Stretch | 1 min (30 s per leg) |
| 15 | Cool-down | 189 Standing Calf Stretch at Wall | 1 min (30 s per leg) |

Weights are 0 everywhere (bodyweight). The user can edit the training afterwards like any other.

> Time-based exercises store **one duration**, not sets (`TrainingExerciseViewModel.Time`), so per-leg
> splits ("20 s per leg") are part of the exercise's Execution text, not separate sets.

---

## 6. User stories & acceptance criteria

**US-1 Find and add the template**
As an older user, I want a template clearly meant for me so I don't have to guess which one is safe.

- `PreparedTrainingsPage` shows a new card "Active Age 60+" with its own image (calm, non-gym style;
  older person with a chair).
- Position: directly after "For beginners" (Q3).
- Tapping it creates a `TrainingEntity` with the 15 exercises from §5 in that order and goes back,
  exactly like the other templates.
- If some exercise isn't in the local DB (old Common version), it's skipped silently, as
  `GetExercisesByCodeNum` already does.

**US-2 Starting values that fit**
As an older user, I want the training to start with sets/reps/seconds I can actually do.

- Each exercise in the new template is created with the values from §5 (sets × reps, or one duration),
  not the generic 3 × default from `TrainingExerciseViewModel.Create`.
- Existing templates are unchanged.

**US-3 Safety note**
As an older user (or their family), I want to know how to exercise safely before I start.

- When the template is selected, a dialog shows a short note (localized) before the training is created:
  - check with your doctor before starting a new exercise program;
  - keep a sturdy chair or a wall within reach;
  - move slowly, breathe normally, don't hold your breath;
  - stop and rest if you feel dizzy, short of breath, or have chest pain.
- One button "Got it" creates the training. Shown every time this template is picked (it's rare, and
  the note matters).
- The note is not repeated on `TrainingImplementPage` (Q5).

**US-4 Clear exercise instructions**
As an older user, I want simple instructions with a safety cue for each movement.

- Every new exercise (§4.3) has StartPosition / Execution / Advice in en and ru, plain words, short
  sentences; Advice always states the support point and the most common mistake.
- Every new exercise has an image, downloaded like the existing ones (`/exercise_images/{CodeNum}.jpg`).

**US-5 Localization**
- Template name, safety note text: en, ru, de, es, pt (`AppResources*.resx` + `AppResources.Designer.cs`).
- Exercise texts: `exercises_en.json`, `exercises_ru.json` in Common (de/es/pt fall back to en, as today).

---

## 7. Success metrics

- The template is picked at least as often as the median of the other 12 (via existing
  `LoggingService.TrackEvent` on template selection; add one if missing).
- Share of users who start (`TrainingImplementPage`) a training created from this template within 7
  days of adding it.

## 8. Dependencies & risks

| Item | Notes |
|---|---|
| Common release | New exercises live in `TrainingDay.Common/Resources/exercises_*.json`; app must bump `ConstantKeys.ExerciseMaxCodeNum` 179 → 189, or `Repository.AddorUpdateExercise` ignores them |
| Server images | 10 new images must be uploaded to the API's `exercise_images/` before release, else the exercises show without pictures |
| Content quality | Exercise texts and the safety note should be reviewed by someone with a fitness/physio background (owner decides who, Q6) |
| Liability | Safety note is advice, not medical clearance; wording must not promise health outcomes |
| Card image | New `Resources/Images/prepared/senior.png` (EmbeddedResource in csproj) |

## 9. Decisions (were open questions)

All proposed answers accepted on 2026-12-12.

| # | Question | Decision |
|---|---|---|
| Q1 | Final template name in en/ru/de/es/pt | "Active Age 60+" / «Активное долголетие 60+» / „Aktiv ab 60" / "Activo 60+" / "Ativo 60+" |
| Q2 | Also ship a second "Active Age 60+ with band" variant using 160/161/165/168/173? | No for v1. Most of the audience has no band |
| Q3 | Card position in the gallery | Directly after "For beginners" |
| Q4 | Add an "age 60+" answer to the AI questionnaire so it picks from the same pool? | Separate follow-up spec |
| Q5 | Repeat the safety note on the first workout start? | No. Selection-time note is enough for v1 |
| Q6 | Who reviews exercise texts for safety? | Owner decides |
| Q7 | New `ExerciseTags.Balance` tag (and filter chip) for 186/187? | Not needed for v1. Muscles + names are enough; reconsider if more balance exercises are added |

## 10. Documentation (per CLAUDE.md)

When implemented: update `README.md` (feature list: new template) and `CLAUDE.md`
(**PreparedTrainingsPage** section: "13 built-in templates", safety dialog, per-exercise default values).
