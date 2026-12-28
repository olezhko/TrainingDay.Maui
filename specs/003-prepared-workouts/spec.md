# Spec 003 — Prepared Workouts Rework

| | |
|---|---|
| **Status** | v2 — approved, implemented, not released |
| **Created** | 2026-12-18 · v2 same day: weights are pre-filled at 80 % of the level weight (US-6), other defaults accepted |
| **Repos affected** | TrainingDay-Maui (app) only |
| **Next step** | [plan.md](plan.md) is written → implementation |

> This document describes **what** and **why**. Technical design belongs in `plan.md`; facts found in
> the current code are collected in §9.
> The questions in §8 are answered.

---

## 1. Problem

The "Add training" page (`PreparedTrainingsPage`) offers 12 ready-made workouts. A user who wants
something specific often can't find it or can't tell whether a workout suits them:

- **Gaps.** The exercise library has exercises for resistance bands, chairs and walls, stretching
  and glutes that no hand-picked template uses. There is nothing for "I only have dumbbells", "I
  have 20 minutes" or "I want to stretch".
- **No information.** A card shows only a photo and a name. Equipment, level, length and exercises
  are unknown until the workout is added.
- **No preview.** One tap immediately saves the workout and returns to the previous page. A wrong
  tap has to be deleted.
- **Content problems.**
  - "Without Inventory" adds **all 52** no-equipment exercises, and "Cardio" adds **all 14**
    exercises tagged with cardio.
  - "Workout for beginners" has no leg exercise but includes the barbell bench press, rated hard.
  - "Maximum Upper Body" contains the deadlift and the elliptical machine, and one "Biceps/Triceps"
    superset pairs a shoulder press with a triceps exercise.
  - Several workouts have 10–13 exercises, about 1.5 hours or more with rests.
  - Every exercise gets 3 × 15, whatever the workout's purpose, and timed exercises get no time.

## 2. Key idea

**A bigger catalogue, described well enough to choose from.** 30 workouts (12 revised, 18 new), each
with a goal, level, length, equipment and muscles. The user narrows the list with filters, opens a
preview, and adds the workout only when it's the right one.

## 3. Goals / non-goals

**Goals**
1. A user with any common equipment set (none, band, dumbbells, full gym) finds at least 10 workouts
   they can do.
2. The user knows what a workout needs and contains **before** adding it.
3. A typical choice takes at most one filter and two taps (open, add).
4. Adding another workout to the catalogue later means adding data, not code.

**Non-goals**
- Multi-week programs or schedules.
- Downloading workouts from the server.
- Saving the user's own workouts as templates, favourites, ratings.
- Changes to the questionnaire ("Let's build your workout"). It stays the entry point for a
  personalised workout.
- Changes to workouts users have already added.

---

## 4. User stories & acceptance criteria

**US-1 See what a workout is about**
As a user, I want to see the main facts on each card, so I can compare workouts without opening them.

- A card shows the photo, name, length ("~30 min"), level and equipment ("No equipment", "Dumbbells",
  "Dumbbells, bench" or "Gym" when machines are needed).
- The grid keeps two columns. Text isn't cut off in any of the five languages at the default font size.

**US-2 Filter by goal**
As a user, I want to pick a goal with one tap.

- A horizontal row of chips above the grid: **All · Strength & muscle · General fitness ·
  Fat loss & cardio · Mobility & recovery**. One is always selected; the default is All.
- The grid updates immediately and scrolls to the top.

**US-3 More filters**
As a user, I want to narrow the list by what I have and how much time I have.

- A filter button next to the chips opens a bottom sheet with:

| Filter | Options | Selection | A workout matches when |
|---|---|---|---|
| Equipment I have | Barbell, Dumbbells, Bench, Machines, Pull-up bar, Resistance band | Multiple | it needs **nothing outside** the selection |
| | No equipment | Excludes the others | it needs no equipment |
| Length | Up to 20 min, 20–45 min, over 45 min | Multiple | its length is in one of the selected ranges |
| Level | Beginner, Intermediate, Advanced | Multiple | its level is selected |
| Muscles | Full body, Chest, Back, Shoulders, Arms, Abs, Legs | Multiple | it **targets** at least one selected group |

- "Up to 20" includes 20 min, "20–45" means more than 20 and up to 45.
- Nothing selected in a filter means it doesn't limit the list. Different filters, and the goal, are
  combined with AND.
- Workouts without equipment also match any equipment selection: someone with dumbbells can do them.
- The muscles a workout targets are assigned by hand (§5), because deriving them from the exercises
  gives odd results, such as cardio machines counting as a leg workout. Full-body workouts match only
  "Full body"; cardio and stretching workouts have no target and are hidden when a muscle is selected.
- The sheet's main button shows the result live: "Show 8 workouts". **Reset** clears the sheet.
- The filter button shows how many filters are active.
- Filters stay while the page is open, including after returning from a preview, and are cleared when
  the user leaves the page (Q3).

**US-4 Nothing found**
- If nothing matches, the page shows a short message, a **Reset filters** button that also resets the
  goal, and a link to the questionnaire.

**US-5 Preview before adding**
As a user, I want to see the exercises before I add the workout.

- Tapping a card opens a preview with the photo, name, a one-sentence description, length, level,
  equipment, target muscles and the exercise list in order.
- Each exercise shows its image, name and sets ("3 × 12", "3 × 12 · 16 kg" or "45 s"). Supersets are visibly grouped.
- **Add to my trainings** saves the workout and opens it in `TrainingExercisesPage`, where it can be
  edited or started. Back from there leads to the Trainings page, not to the catalogue.
- Going back from the preview saves nothing.
- A double tap on the button adds the workout once.

**US-6 Sensible sets**
As a user, I want sets that fit the workout, not 3 × 15 everywhere.

- The number of sets is set per workout (§5). Repetitions and times come from the exercise's values
  for the workout's level, the same data the questionnaire uses.
- Weights are pre-filled with **80 %** of the level weight, for everyone. That is the middle between the
  questionnaire's values for men (100 %) and women (60 %); this page doesn't know the gender (Q1).
  They are converted to the user's unit and rounded the same way as in the questionnaire. Exercises
  without a level weight, such as bodyweight ones, stay at 0.
- The preview says that weights are a suggestion to adjust.

**US-7 Other ways to create a workout stay**
- The questionnaire button stays at the top and "Create new" at the bottom. Both work as today and
  aren't affected by filters.

---

## 5. Catalogue

The equipment is derived from the exercises' tags, so it can't disagree with the content. Lengths are
estimates with the questionnaire's minutes per set (1.5–3, rest included), rounded to 5 minutes.
Names are working titles in English. 1–12 replace today's workouts, 13–30 are new.

| # | Template | Goal | Level | Sets | Min | Muscles | Equipment | Exercises (`CodeNum`) |
|---|---|---|---|---|---|---|---|---|
| 1 | Workout for beginners | General fitness | Beginner | 2 | 30 | Full body | dumbbells, bench, machines | Incline leg press (66), Machine chest press (37), Wide-grip lat pull-down (56), Seated Dumbbell Press (6), Lying leg curl (74), Biceps Cable curl (16), Triceps rope push-down (27), Crunch on the bench (43) |
| 2 | Morning workout | Mobility & recovery | Beginner | 2 | 15 | Full body | none | Shoulder Rolls (140), Alternating Arm Swings Up and Down (143), Side Bends (141), Standing Knee Raises (139), Leg Raises Backward (142), Bodyweight squat (84), Pushups (83), Curtsy Lunge (115) |
| 3 | Fitness | General fitness | Intermediate | 3 | 40 | Full body | none | Basic Squat With Side Leg Lift (117), Spiderman push-up (111), Incline lunge (119), Shoulder tap push-up (110), Bodyweight Calf Raise (116), Superman (103), Pilates Crunch (118) |
| 4 | Cardio | Fat loss & cardio | Beginner | 2 | 20 | – | none | Jumping Jacks (132), Jump Rope (102), Bodyweight squat (84), Standing Under-knee Clap (144), Mountain Climber (138), Seated Marching (182) |
| 5 | Flat stomach | Strength & muscle | Intermediate | 4 | 40 | Abs | bench, machines | Decline twisting sit-up (45), Kneeling cable crunch (46), Captain’s Chair Leg Raise (87), Oblique Crunch (50), Plank (elbows) (126) |
| 6 | No equipment: full body | General fitness | Beginner | 2 | 30 | Full body | none | Bodyweight squat (84), Pushups (83), Glute Bridge (148), Curtsy Lunge (115), Superman (103), Mountain Climber (138), Pilates Crunch (118), Plank (elbows) (126) |
| 7 | Wide shoulders | Strength & muscle | Intermediate | 4 | 50 | Shoulders | barbell, dumbbells, bench, machines | Barbell Shoulder Press (5), Seated Dumbbell Press (6), Standing Dumbbell Side Lateral Raise (8), Reverse Machine Flyes (11), Upright Barbell Row (3) |
| 8 | Strong back | Strength & muscle | Advanced | 4 | 60 | Back | barbell, dumbbells, machines, pull-up bar | Pull-up (51), Bent Over Barbell Row (52), Wide-grip lat pull-down (56), Seated Cable Rows (58), Dumbbell bent-over lateral raise (10), Hyperextension (73) |
| 9 | Maximum upper body | Strength & muscle | Advanced | 4 | 60 | Chest, Back, Shoulders, Arms | barbell, dumbbells, bench, machines | Barbell bench press (31), Wide-grip lat pull-down (56), Seated Dumbbell Press (6), Bent Over Barbell Row (52), Dumbbell curl (89), Triceps rope push-down (27) |
| 10 | Strong arms | Strength & muscle | Intermediate | 4 | 60 | Arms | barbell, dumbbells, bench, machines | Close-grip barbell bench press (22), Wide-Grip Standing Barbell Curl (13), Triceps rope push-down (27), Biceps Cable curl (16), Bench dip (23), Hammer Curls (14) |
| 11 | Strong legs and thighs | Strength & muscle | Advanced | 4 | 60 | Legs | barbell, machines | Barbell squat (62), Barbell Romanian deadlift (72), Incline leg press (66), Lying leg curl (74), Leg extension (69), Machine standing calf raise (77) |
| 12 | Biceps/triceps supersets | Strength & muscle | Intermediate | 4 | 60 | Arms | barbell, dumbbells, bench, machines | Wide-Grip Standing Barbell Curl (13), Close-grip barbell bench press (22), Concentration biceps curl (18), EZ Bar Skull Crusher (24), Hammer Curls (14), Triceps rope push-down (27) |
| 13 | Barbell strength basics | Strength & muscle | Advanced | 5 | 60 | Full body | barbell, bench | Barbell squat (62), Barbell bench press (31), Bent Over Barbell Row (52), Standing barbell Press (4) |
| 14 | Push day | Strength & muscle | Intermediate | 4 | 50 | Chest, Shoulders, Arms | barbell, dumbbells, bench, machines | Barbell bench press (31), Incline Dumbbell Bench Press (145), Barbell Shoulder Press (5), Standing Dumbbell Side Lateral Raise (8), Triceps rope push-down (27) |
| 15 | Pull day | Strength & muscle | Intermediate | 4 | 60 | Back, Arms | barbell, dumbbells, machines, pull-up bar | Chin-up (153), Bent Over Barbell Row (52), Seated Cable Rows (58), Face Pull (154), Wide-Grip Standing Barbell Curl (13), Hammer Curls (14) |
| 16 | Chest | Strength & muscle | Intermediate | 4 | 50 | Chest | barbell, dumbbells, bench, machines | Barbell bench press (31), Incline Dumbbell Bench Press (145), Hammer Strength Bench Press (123), Machine fly (40), Cable Crossover (41) |
| 17 | Glutes: gym | Strength & muscle | Intermediate | 4 | 50 | Legs | barbell, dumbbells, bench, machines | Barbell Hip Thrust (147), Bulgarian Split Squat (149), Barbell Romanian deadlift (72), Hyperextension (73), Machine seated hip abduction (125) |
| 18 | Machines only: full body | General fitness | Beginner | 2 | 30 | Full body | machines | Incline leg press (66), Machine chest press (37), Machine Lat Pulldown (100), Seated Cable Rows (58), Seated leg curl (76), Seated triceps machine press (136), Hyperextension (73) |
| 19 | Dumbbells: full body | General fitness | Beginner | 2 | 25 | Full body | dumbbells | Dumbbell Goblet Squat (146), Bent-over two-arm dumbbell row (131), Pushups (83), Standing Dumbbell Side Lateral Raise (8), Dumbbell rear lunge (85), Dumbbell curl (89), Plank (elbows) (126) |
| 20 | Dumbbells and bench: upper body | Strength & muscle | Intermediate | 4 | 60 | Chest, Back, Shoulders, Arms | dumbbells, bench | Dumbbell Bench Press (34), One-Arm Dumbbell Row (55), Seated Dumbbell Press (6), Dumbbell Flyes (38), Dumbbell Standing Biceps Curl (20), Dumbbell One-Arm Triceps (29) |
| 21 | Band: full body | General fitness | Beginner | 2 | 30 | Full body | band | Resistance Band Squat (171), Resistance Band Chest Press (163), Resistance Band Bent-Over Row (161), Resistance Band Overhead Press (165), Resistance Band Romanian Deadlift (175), Resistance Band Biceps Curl (168), Resistance Band Triceps Pushdown (170) |
| 22 | Band: glutes | Strength & muscle | Beginner | 3 | 40 | Legs | band | Resistance Band Squat (171), Banded Glute Bridge (172), Banded Lateral Walk (173), Banded Clamshell (174), Resistance Band Glute Kickback (176) |
| 23 | Home glutes and legs | General fitness | Beginner | 2 | 25 | Legs | none | Bodyweight squat (84), Glute Bridge (148), Curtsy Lunge (115), Incline lunge (119), Leg Raises Backward (142), Standing Side Leg Raise (184) |
| 24 | Home abs | General fitness | Beginner | 2 | 20 | Abs | none | Pilates Crunch (118), Russian Twist (156), Dead Bug (157), Reverse crunch (47), Bicycle Crunch on Forearms (137), Side plank (98), Plank (elbows) (126) |
| 25 | HIIT without equipment | Fat loss & cardio | Advanced | 3 | 20 | – | none | Jumping Jacks (132), Jump squat (133), Mountain Climber (138), Jump Up Burpee (135), Jumping Lunges (134) |
| 26 | Cardio machines | Fat loss & cardio | Beginner | 2 | 30 | – | machines | Exercise bike (92), Elliptical machine (127), Rowing Machine (Indoor Rower) (97) |
| 27 | Street workout | Strength & muscle | Advanced | 4 | 60 | Full body | pull-up bar | Pull-up (51), Chin-up (153), Pushups (83), One-leg push-up (109), Hanging leg and hip raise (48), Bodyweight squat (84) |
| 28 | Gentle start (chair and wall) | Mobility & recovery | Beginner | 2 | 15 | Full body | none | Seated Marching (182), Chair Sit-to-Stand (180), Wall Push-up (181), Seated Knee Extension (183), Standing Side Leg Raise (184), Toe Raises (185), Heel-to-Toe Walk (186), Single-Leg Stand (187) |
| 29 | Stretch and recovery | Mobility & recovery | Beginner | 2 | 10 | – | none | Shoulder Rolls (140), Alternating Arm Swings Up and Down (143), Side Bends (141), Forward Fold (99), Seated Hamstring Stretch (188), Standing Calf Stretch at Wall (189) |
| 30 | Core and posture | Mobility & recovery | Beginner | 2 | 10 | Abs, Back | none | Dead Bug (157), Bird Dog (158), Glute Bridge (148), Superman (103), Prone Shoulder W-Raise (96), Side plank (98) |

Notes
- No. 12 keeps its supersets: exercises 1+2, 3+4, 5+6.
- No. 11, 14 and 15 together form a push / pull / legs split.
- In no. 28, a chair and a wall don't count as equipment; the name mentions them.

**Coverage** (number of workouts per selection)

| | Matches |
|---|---|
| Goal | Strength & muscle 15 · General fitness 8 · Fat loss & cardio 3 · Mobility & recovery 4 |
| Level | Beginner 14 · Intermediate 10 · Advanced 6 |
| Length | Up to 20 min 7 · 20–45 min 10 · Over 45 min 13 |
| Muscles | Full body 10 · Chest 4 · Back 5 · Shoulders 4 · Arms 6 · Abs 3 · Legs 4 |
| Equipment I have | None 10 · Band 12 · Dumbbells 11 · Dumbbells + bench 12 · Pull-up bar 11 · Everything 30 |

Weak spots: no strength & muscle workout without any equipment, and only three for fat loss & cardio.

## 6. Non-functional requirements

- **NF-1 Offline:** the whole feature works without a connection.
- **NF-2 Existing data:** no database change. Trainings added earlier are not touched.
- **NF-3 Performance:** the exercise table is read once per visit, off the UI thread, and not again
  when returning from a preview. Filtering feels instant. Adding a workout runs in one transaction.
- **NF-4 Localization:** names, descriptions and filter texts in en/ru/de/es/pt (18 new names and
  30 descriptions per language).
- **NF-5 Accessibility:** chips and cards are readable by a screen reader, including the selected
  state; light and dark theme follow the colour rules in `CLAUDE.md`.
- **NF-6 Tests:**
  - every `CodeNum` in the catalogue exists in the library, and no workout contains one twice;
  - the filter rules of US-3, including the equipment rule and combinations;
  - every target muscle group is worked by at least one exercise of the workout;
  - each goal, level, length, muscle and single equipment option returns at least one workout;
  - sets, weights (80 %, kg and lbs), times and supersets of an added workout.
- **NF-7 Docs:** `README.md` and `CLAUDE.md` are updated in the same change.

## 7. Success metrics

Analytics events without personal data: preview opened and workout added (with the workout's name key),
filter used (which kind), nothing found. Useful numbers: share of previews that end in adding, share
of visits that end without any workout, and which workouts nobody picks.

## 8. Questions and decisions

| # | Question | Decision |
|---|---|---|
| Q1 | Pre-fill weights from the level data? It has kg values for every library exercise, but they are calibrated for men. The questionnaire asks for gender and applies 0.6 for women; here we don't know it. | Yes, at a middle value: 80 % of the level weight (US-6). |
| Q2 | Is the catalogue in §5 right: which workouts to add, drop or change? | As listed. |
| Q3 | Should the selected equipment be remembered between visits? | Not in this version. |
| Q4 | 18 new workouts need photos. `chest.png`, `press.png` and `shoulders.png` are already in the app but unused. Who provides the rest? | Use `chest.png` for no. 16, `press.png` (leg raises on a bar) for no. 27 and `shoulders.png` for no. 20. The other 15 reuse the closest existing photo until new ones are provided or approved. |
| Q5 | Should the preview let the user remove or swap exercises before adding? | No, `TrainingExercisesPage` opens right after adding and already does this. |

## 9. Current-state notes (for planning)

- The 12 templates are hardcoded in `PreparedTrainingsPageViewModel.FillTrainings()` (about 210 lines)
  and rebuilt with a full exercise read on every `OnAppearing`. See LM-03, GOD-06 and MAGIC-06 in
  `CLEAN_CODE_VIOLATIONS.md`, VM-21 in `PERFORMANCE_ISSUES.md`.
- `ItemSelected` saves without a transaction and goes back (`..`). `CLAUDE.md` says it opens
  `TrainingExercisesPage`, which isn't true today; US-5 makes it so.
- `SaveNewTrainingViewModelToDatabase` doesn't set `SuperSetEntity.Count`;
  `WorkoutQuestinariumService` does. "Create new" uses the same method.
- Reusable: `MuscleGroupCatalog`, `WorkoutEquipment` and `WorkoutLevel` enums, the equipment-tag map
  in `WorkoutQuestinariumService` (private today), `exercise_levels.json` (covers all 186 library
  exercises), the `BottomSheet` control.
- `FilterPage` filters *exercises* and has no bench, machine or pull-up bar option, so it can't be
  reused as is.
- Timed exercises store one duration, not sets, so the Sets column in §5 doesn't apply to them.
- `ExerciseListPageViewModel` checks that the previous page is `PreparedTrainingsPage` to return to
  the Trainings tab; "Create new" depends on it.
