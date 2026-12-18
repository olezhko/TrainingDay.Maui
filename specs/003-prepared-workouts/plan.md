# Plan 003 — Prepared Workouts Rework

| | |
|---|---|
| **Spec** | [spec.md](spec.md) (v2, approved) |
| **Created** | 2026-12-18 |
| **Scope** | TrainingDay-Maui only · no database change · no new packages |
| **Next step** | Implemented; device check and photos are open |

---

## 1. Design in short

```
PreparedWorkoutCatalog (static data)
        │
PreparedWorkoutService ──reads──► Repository, exercise_levels.json
        │  GetWorkoutsAsync / CreateTraining
        ▼
PreparedTrainingsPageViewModel ──► PreparedWorkoutFilter.Matches (pure)
        │                     └──► PreparedWorkoutFilterSheet
        ▼ passes the workout as a navigation parameter
PreparedWorkoutPreviewPage ──Add──► service ──► //workouts/TrainingExercisesPage?ItemId=…
```

| Decision | Why |
|---|---|
| Catalogue is a C# list, not JSON | Enum values and text keys are checked by the compiler. A new workout is still one entry plus its texts and photo. |
| Filter rules are a pure static method | Testable without UI; the sheet's live count and the grid use the same code. |
| Filter is a `BottomSheet`, preview is a page | The sheet keeps the results visible behind it. The preview needs a scrolling list and normal back navigation. |
| The sheet edits a draft | Closing it with the backdrop or Back changes nothing; "Show N workouts" applies it. |
| Own equipment filter, `FilterPage` untouched | It filters exercises by different rules (spec §9). |

## 2. New files

### `Models/PreparedWorkouts/`

```csharp
public enum PreparedWorkoutGoal { StrengthAndMuscle, GeneralFitness, FatLossAndCardio, MobilityAndRecovery }
public enum PreparedWorkoutTarget { FullBody, Chest, Back, Shoulders, Arms, Abdominals, Legs }
public enum PreparedWorkoutLength { Short, Medium, Long }   // ≤ 20, ≤ 45, > 45 min

// One catalogue entry; Id is stable and used for analytics
public sealed record PreparedWorkoutDefinition(
    string Id, string NameKey, string DescriptionKey, string Image,
    PreparedWorkoutGoal Goal, WorkoutLevel Level, int Sets, int Minutes,
    IReadOnlyList<PreparedWorkoutTarget> Targets,
    IReadOnlyList<int> CodeNums,
    IReadOnlyList<IReadOnlyList<int>> SuperSets);   // groups of CodeNums, usually empty

// A definition combined with the exercise library
public sealed record PreparedWorkout(
    PreparedWorkoutDefinition Definition,
    IReadOnlySet<WorkoutEquipment> Equipment,
    IReadOnlyList<GeneratedWorkoutExercise> Exercises);

public sealed record PreparedWorkoutFilter(...);    // goal, equipment, no-equipment flag, lengths, levels, targets
```

- `PreparedWorkoutCatalog` holds the 30 entries of spec §5, in that order.
- `PreparedWorkoutFilter.Matches(PreparedWorkout)` implements US-3; `ActiveCount` counts filter kinds
  in use, without the goal.
- `GeneratedWorkoutExercise` (exercise, sets JSON, superset number) exists already and is reused.

### `Services/PreparedWorkoutService.cs` (`IPreparedWorkoutService`)
- `Task<IReadOnlyList<PreparedWorkout>> GetWorkoutsAsync()` reads the exercises once in `Task.Run`,
  derives the equipment from the tags and builds the sets. A missing `CodeNum` is skipped and logged.
- `int CreateTraining(string name, IReadOnlyList<GeneratedWorkoutExercise> exercises)` saves everything in
  one transaction and returns the training's id. The preview calls it in `Task.Run`; "Create new" calls it
  synchronously, because the trainings page reloads right after.
- **Sets:** `Sets` × (level weight × 0.8, level repetitions). Timed exercises get the level's seconds
  as one duration. The goal factors of the questionnaire are not applied.

### `Services/WorkoutWriter.cs`, `Services/WeightRounding.cs`, `Models/ExerciseEquipment.cs`
Moved out of `WorkoutQuestinariumService` so both services share them, without changing its behaviour:
the transactional save of `GeneratedWorkoutExercise`s (including `SuperSetEntity.Count`), `RoundWeight`
with the lbs conversion, and the tag → `WorkoutEquipment` map.

### UI
- `Controls/PreparedWorkoutFilterSheet.xaml(.cs)`: derives from `BottomSheet`; chips per filter,
  **Reset** (`SecondActionButton`) and "Show N workouts" (`ActionButton`, plural form via the existing
  plural helper). With 0 results the button stays enabled and leads to the empty state.
- `ViewModels/PreparedWorkoutFilterViewModel.cs`: the draft and its live count. "No equipment" and the
  other equipment chips switch each other off.
- `Views/PreparedWorkoutPreviewPage.xaml(.cs)` and `ViewModels/Pages/PreparedWorkoutPreviewPageViewModel.cs`:
  a `CollectionView` with the facts as header and the exercises as items; the **Add** button is fixed
  at the bottom. `AsyncRelayCommand` blocks a double tap.

## 3. Changed files

| File | Change |
|---|---|
| `PreparedTrainingsPageViewModel` | `FillTrainings` and its helpers are removed. Loads through the service once per page instance and exposes goals, filtered list, active filter count, empty state. "Create new" stays. |
| `PreparedTrainingsPage.xaml(.cs)` | Goal chips, filter button with badge, new card, `EmptyView`, sheet. Android Back closes an open sheet first. View model comes from DI. |
| `PreparedTrainingViewModel` | Becomes the card: name, photo, "~30 min", level and equipment text. |
| `PreparedSuperSet` | Deleted. |
| `WorkoutQuestinariumService` | Uses the extracted helpers. |
| `MauiProgram`, `AppShell` | Register the service, view models and pages (transient) and the preview route. |
| `AppResources*.resx`, `AppResources.Designer.cs` | 18 names, 30 descriptions, chip, filter, preview and empty-state texts in 5 languages. |
| `README.md`, `CLAUDE.md` | New pages, control and service; `PreparedTrainingsPage` section. |

`SaveNewTrainingViewModelToDatabase` is removed; "Create new" saves through the service too.
`PreparedTrainingsPage` must keep its type name: `ExerciseListPageViewModel` checks for it.

## 4. Photos
`Image` names the embedded resource. Nos. 16, 20 and 27 use the so far unused `chest.png`,
`shoulders.png` and `press.png`. The other 15 new workouts reuse the closest existing photo until new ones are delivered, so swapping one later is a
change to its catalogue entry.

## 5. Tests

| File | Covers |
|---|---|
| `PreparedWorkoutCatalogTests` | Runs against the real library JSON: all `CodeNum`s exist, none twice in a workout, every target worked, supersets only reference own exercises, ids unique, texts present in all 5 languages, photo exists |
| `PreparedWorkoutFilterTests` | Every rule of US-3, the limits 20 and 45 min, AND between filters, every single option returns something |
| `PreparedWorkoutServiceTests` | Sets per workout, 80 % weight in kg and lbs, bodyweight stays 0, time, supersets, order |
| `WorkoutQuestinariumServiceTests` (existing) | Must pass unchanged after the extraction |

On a device: all five languages, light and dark theme, small screen, TalkBack, Back from sheet,
preview and the new training.

## 6. Risks

| Risk | Mitigation |
|---|---|
| 80 % is still too heavy for some users | The preview says weights are a suggestion; the training opens for editing right after adding. |
| Extraction changes the questionnaire | Done as a separate first step, with the existing tests. |
| 30 photos slow down scrolling | Photos are small (under 170 KB) and cards are virtualized; check on a low-end Android device. |
| Translations of de/es/pt names | Machine-quality at first; ask a native speaker to review before release. |

## 7. Order of work

1. Extract the shared helpers from `WorkoutQuestinariumService`; existing tests stay green.
2. Models, catalogue, filter and their tests.
3. `PreparedWorkoutService` and its tests.
4. Texts in 5 languages.
5. Preview page, then the list page with goal chips and cards.
6. Filter sheet and empty state.
7. Analytics events, docs, device check.
