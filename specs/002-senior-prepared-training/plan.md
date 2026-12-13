# Plan 002 — Prepared Training for Older Adults (60+)

| | |
|---|---|
| **Spec** | [`spec.md`](spec.md) v1.1 (approved, Q1–Q7 decided) |
| **Status** | Draft — awaiting review |
| **Created** | 2026-12-12 |
| **Next step** | `tasks.md` |

This is the **how**. Scope and decisions are in the spec. Section numbers like §4.3 point to the spec.

---

## 1. Overview

Three independent work streams, then one release:

| Stream | Repo | Output |
|---|---|---|
| **A. Library content** | TrainingDay-Core → `TrainingDay.Common` | 10 new exercises (CodeNum 180–189) in `exercises_en.json`, `exercises_ru.json`, `exercise_levels.json` |
| **B. Server assets** | TrainingDay-Core → API (prod data) | 10 images `exercise_images/180.jpg … 189.jpg`, exercises in the admin editor DB |
| **C. App** | TrainingDay-Maui | Template definition, per-exercise defaults, safety dialog, card image, strings, docs, tests |

C depends on A at build time (Common is a project reference). B must be live **before** the app
release, otherwise the new exercises show up without pictures. Exercises still work without images
because `DownloadImagesAsync` skips failures.

---

## 2. Stream A — Common library content

### 2.1 `exercises_en.json` / `exercises_ru.json`

Add 10 entries in the existing `BaseExercise` shape, appended in CodeNum order:

```json
{
  "Name": "Chair Sit-to-Stand",
  "Description": {
    "StartPosition": "...",
    "Execution": "...",
    "Advice": "..."
  },
  "MusclesString": "Quadriceps,Buttocks,Thighs",
  "Tags": "ExerciseByReps,CanDoAtHome,DatabaseExercise",
  "DifficultLevel": 1,
  "CodeNum": 180
}
```

| CodeNum | Tags | MusclesString |
|---|---|---|
| 180 Chair Sit-to-Stand | `ExerciseByReps,CanDoAtHome,DatabaseExercise` | `Quadriceps,Buttocks,Thighs` |
| 181 Wall Push-up | `ExerciseByReps,CanDoAtHome,DatabaseExercise` | `Chest,Triceps,ShouldersFront` |
| 182 Seated Marching | `ExerciseByReps,CanDoAtHome,DatabaseExercise` | `Abdominal,Quadriceps,Cardio` |
| 183 Seated Knee Extension | `ExerciseByReps,CanDoAtHome,DatabaseExercise` | `Quadriceps` |
| 184 Standing Side Leg Raise | `ExerciseByReps,CanDoAtHome,DatabaseExercise` | `Buttocks,Thighs` |
| 185 Toe Raises | `ExerciseByReps,CanDoAtHome,DatabaseExercise` | `ShinAnteriorTibialis` |
| 186 Heel-to-Toe Walk | `ExerciseByTime,CanDoAtHome,DatabaseExercise` | `Caviar,Abdominal` |
| 187 Single-Leg Stand | `ExerciseByTime,CanDoAtHome,DatabaseExercise` | `Buttocks,Caviar,Abdominal` |
| 188 Seated Hamstring Stretch | `ExerciseByTime,CanDoAtHome,Flexibility,DatabaseExercise` | `Thighs,LowerBack` |
| 189 Standing Calf Stretch at Wall | `ExerciseByTime,CanDoAtHome,Flexibility,DatabaseExercise` | `Caviar` |

**Text rules (US-4):**
- Short sentences, no gym jargon.
- **Execution** is written as steps, because `InstructionStepsView` numbers them. Timed exercises show
  as bullets.
- Per-leg instructions go into Execution, because time-based exercises have no sets (spec §5 note).
  Examples: "Hold 20 seconds, switch legs, repeat", "30 seconds each leg".
- **Advice** always names the support point (chair back / wall) and the most common mistake.
- de / es / pt are not added. `ResourceExtension.LoadResourceAsync` falls back to `_en`, the same as
  for all current exercises.

### 2.2 `exercise_levels.json`

One entry per new exercise, so the AI questionnaire (`WorkoutQuestinariumService`) gets sensible
values if it picks them:

| Kind | Beginner | Medium | Profi |
|---|---|---|---|
| Reps (180–185) | `Repetitions` 8 | 12 | 15 |
| Balance (186, 187) | `Seconds` 30 | 60 | 90 |
| Stretch (188, 189) | `Seconds` 30 | 45 | 60 |

No `Weight` key. These are bodyweight exercises, matching existing `ExerciseByReps` entries like 116.

### 2.3 Validation

Add `TrainingDay.Common` resource checks in the Maui test project (it already references the app,
which references Common). See §5.

---

## 3. Stream B — server assets

1. Produce 10 images. They must match the existing exercise images in style and size: same format
   (`.jpg`), similar resolution to the current `exercise_images/*.jpg`, and they must clearly show the
   chair or wall.
2. Upload each image through the existing admin endpoint in `ExercisesController`. The endpoint takes
   `CodeNum` + `ImageFile` and writes to `wwwroot/exercise_images/{CodeNum}.jpg`.
3. Add the 10 exercises through the admin exercise editor as well (`GetLastCodeAsync` / editor flow),
   so the server's exercise list and the AI exercise query (`GetExercisesByQueryAsync`) know them. They
   must get the same CodeNums 180–189.
4. Check: `GET {ApiBaseUrl}/exercise_images/180.jpg` … `189.jpg` all return 200.

No API contract change.

---

## 4. Stream C — app

### 4.1 Template definition (Models)

A plain data record, no UI types, so it can live in `Models/` and be unit-tested:

```csharp
// Models/PreparedExercise.cs
/// <summary>One exercise of a built-in template with its starting values.</summary>
public sealed record PreparedExercise(int CodeNum, int Sets = 0, int Repetitions = 0, TimeSpan? Time = null);
```

```csharp
// Models/PreparedTemplates.cs
public static class PreparedTemplates
{
    public const string ActiveAgeKey = "active_age_60";

    public static IReadOnlyList<PreparedExercise> ActiveAge { get; } =
    [
        new(90,  Time: TimeSpan.FromMinutes(3)),
        new(182, Sets: 1, Repetitions: 20),
        new(140, Sets: 1, Repetitions: 10),
        new(143, Sets: 1, Repetitions: 10),
        new(180, Sets: 2, Repetitions: 8),
        new(181, Sets: 2, Repetitions: 10),
        new(183, Sets: 2, Repetitions: 10),
        new(116, Sets: 2, Repetitions: 10),
        new(184, Sets: 2, Repetitions: 8),
        new(142, Sets: 2, Repetitions: 8),
        new(185, Sets: 2, Repetitions: 10),
        new(186, Time: TimeSpan.FromMinutes(1)),
        new(187, Time: TimeSpan.FromMinutes(1)),
        new(188, Time: TimeSpan.FromMinutes(1)),
        new(189, Time: TimeSpan.FromMinutes(1)),
    ];
}
```

The order of the list is the order of the training (spec §5). The existing 12 templates stay as they
are; moving them onto `PreparedExercise` is out of scope.

### 4.2 Per-exercise defaults (ViewModels) — US-2

Today `TrainingExerciseViewModel.Create(ExerciseEntity)` always gives 3 × `WeightAndRepsViewModel.CreateDefault()`
(0 kg × 15) and leaves `Time` empty. Add an overload:

```csharp
// ViewModels/TrainingExerciseViewModel.cs
public static TrainingExerciseViewModel Create(ExerciseEntity exercise, PreparedExercise defaults)
{
    var item = Create(exercise);
    if (defaults.Time is { } time && item.Tags.Contains(ExerciseTags.ExerciseByTime))
    {
        item.Time = time;
    }
    else if (defaults.Sets > 0 && defaults.Repetitions > 0)
    {
        item.WeightAndRepsItems = new(Enumerable.Range(0, defaults.Sets)
            .Select(_ => new WeightAndRepsViewModel(WeightAndRepsViewModel.DefaultWeight, defaults.Repetitions)));
    }
    return item;
}
```

- If the defaults don't match the exercise type (e.g. a library edit changed the type), it falls back
  to the generic defaults rather than saving a broken `WeightAndRepsString`.
- Saving is unchanged. `TrainingExerciseMapper.ToEntity` → `ConvertJson` already serializes
  `WeightAndRepsItems` or `Time` by tag.

### 4.3 Page view model — US-1, US-3

`PreparedTrainingViewModel`: add two optional properties.

```csharp
/// <summary>Stable id for analytics; Name is localized.</summary>
public string? Key { get; init; }

/// <summary>Shown in a dialog before the training is created; null for most templates.</summary>
public string? SafetyNote { get; init; }
```

`PreparedTrainingsPageViewModel`:

1. **Helper** next to `GetExercisesByCodeNum`:
   ```csharp
   private static ObservableCollection<TrainingExerciseViewModel> GetExercisesByTemplate(
       List<ExerciseEntity> baseExercises, IReadOnlyList<PreparedExercise> template)
   ```
   It skips CodeNums missing from the DB, the same way `GetExercisesByCodeNum` does. Use a dictionary
   by CodeNum instead of `FirstOrDefault` per item.
2. **Card** in `FillTrainings()`: built with the existing `CreatePreparedTraining(...)` helper and
   inserted **right after `preparedTrainingForBeginners`** (Q3). Set
   `Key = PreparedTemplates.ActiveAgeKey`, `SafetyNote = AppResources.ActiveAgeSafetyNote`, image
   `TrainingDay.Maui.Resources.Images.prepared.active_age.png`. `CreatePreparedTraining` gets optional
   `key` / `safetyNote` parameters.
3. **`ItemSelected`**:
   ```csharp
   if (selectedTraining.SafetyNote is not null)
   {
       await MessageManager.DisplayAlert(AppResources.ActiveAgeSafetyTitle, selectedTraining.SafetyNote, AppResources.GotItString);
   }
   selectedTraining.CreateTraining.Invoke();
   SaveNewTrainingViewModelToDatabase(...);
   LoggingService.TrackEvent($"{GetType().Name}: Prepared training added {selectedTraining.Key ?? selectedTraining.Name}");
   await Shell.Current.GoToAsync("..");
   ```
   The single-button alert matches spec US-3. `ItemSelectedCommand` is already an `AsyncRelayCommand`,
   so a double tap can't add the training twice. The `TrackEvent` line serves the success metric
   (spec §7) and is added for all templates.

Layering: `Models/PreparedTemplates` has no UI references. The VM layer turns it into view models.
No Repository changes.

### 4.4 Constants

`Extensions/ConstantKeys.cs`: `ExerciseMaxCodeNum` 179 → **189**. Without it,
`Repository.AddorUpdateExercise` drops the new exercises and `DownloadImagesAsync` never fetches their
images. Existing users get the new exercises on the next app start through the existing
`AddorUpdateExercise` merge. No DB migration is needed.

### 4.5 Strings — US-5

Add to `AppResources.resx`, `.ru.resx`, `.de.resx`, `.es.resx`, `.pt.resx` and by hand to
`AppResources.Designer.cs` (and to the `.ru` / `.de` designer files if they list keys):

| Key | en | ru |
|---|---|---|
| `PreparedActiveAge` | Active Age 60+ | Активное долголетие 60+ |
| `ActiveAgeSafetyTitle` | Before you start | Перед началом |
| `ActiveAgeSafetyNote` | (4 bullets from spec US-3) | (4 пункта) |

de / es / pt names: „Aktiv ab 60" / "Activo 60+" / "Ativo 60+" (Q1). The safety text is translated
for all five languages. `GotItString` already exists.

### 4.6 Card image

New `Resources/Images/prepared/active_age.png`, in the same size and style as the other `prepared/*.png`.
Add it to `TrainingDay.Maui.csproj` as `<EmbeddedResource Include="Resources\Images\prepared\active_age.png" />`,
next to the existing entries.

### 4.7 Docs (CLAUDE.md rule)

- `README.md`: feature list gets the "Active Age 60+" template (chair and wall, balance, safety note).
- `CLAUDE.md` → **PreparedTrainingsPage**: "Gallery of 13 built-in workout templates (…, Active Age
  60+)". Also add: "Templates may set per-exercise starting values (`PreparedExercise`, `PreparedTemplates`
  in `Models/`) and a safety note shown before creation."

---

## 5. Tests (`TrainingDay.Maui.Tests`, NUnit)

New `Models/PreparedTemplatesTests.cs` and a case in `ViewModels/`:

| Test | Checks |
|---|---|
| `ActiveAge_AllCodeNumsExistInLibrary` | Load `exercises` (en) via `ResourceExtension.LoadResourceAsync`; every template CodeNum is present |
| `ActiveAge_AllCodeNumsWithinMax` | every CodeNum ≤ `ConstantKeys.ExerciseMaxCodeNum`, which catches a forgotten bump |
| `ActiveAge_DefaultsMatchExerciseType` | `Time` set ⇔ exercise has `ExerciseByTime`; Sets/Reps set ⇔ `ExerciseByReps` / `ByRepsAndWeight` |
| `ActiveAge_NoUnsafeExercises` | template has no exercise from the spec §4.2 exclusion list, and no `BarbellExist` / `MachineExist` / `DumbbellExist` / `BenchExist` tags |
| `NewExercises_ExistInEnAndRu` | 180–189 are present in both `exercises_en` and `exercises_ru`, with non-empty StartPosition / Execution / Advice |
| `NewExercises_HaveLevels` | 180–189 have an `exercise_levels.json` entry |
| `Create_WithRepsDefaults_SetsSetsAndReps` | `TrainingExerciseViewModel.Create(entity, new(180, 2, 8))` → 2 items × 8 reps, weight 0 |
| `Create_WithTimeDefaults_SetsTime` | time exercise → `Time == 1 min` and serialized `WeightAndRepsString` round-trips |
| `Create_WithMismatchedDefaults_FallsBack` | Time defaults on a reps exercise → generic 3 × default |

If `LoadResourceAsync` can't run under the test host because the Common assembly resources aren't
reachable, read the JSON files from the `../TrainingDay-Core` path instead. **Check this first
when implementing.**

**Manual check (Android + iOS):**
1. Fresh install → card appears second, with its image.
2. Tap the card → safety dialog → Got it → training has 15 exercises with the §5 values.
3. Exercise pages for 180–189 show text and images, en and ru.
4. Upgrade install with existing data → new exercises appear in `ExerciseListPage`, and existing
   trainings are unchanged.
5. Run the workout through `TrainingImplementPage` (time exercises count down the 1 min).

---

## 6. Order of work & release

1. **A** — Common JSON + levels (PR in TrainingDay-Core).
2. **C** — app code + strings + tests against the local Common (PR in TrainingDay-Maui). Can start in
   parallel with step 1 using a local Common branch.
3. **B** — images + admin editor entries on the server. Must be done before step 4.
4. App release.

**Rollback:** removing the card is a one-line change. The exercises can stay in the library; they're
useful on their own.

## 7. Risks

| Risk | Mitigation |
|---|---|
| Forgot to bump `ExerciseMaxCodeNum` → exercises silently missing | Test `ActiveAge_AllCodeNumsWithinMax` |
| CodeNum clash with exercises being added in parallel on the server editor | Reserve 180–189 in the editor before starting step 1 |
| Images not live at release | Release checklist item 3; the app still works without images |
| Exercise text quality / safety | Review by the owner's chosen reviewer (Q6) before merging step 1 |
| de/es/pt users see English exercise texts | Same as all current exercises; out of scope |

## 8. Files touched

**TrainingDay-Core:** `TrainingDay.Common/Resources/exercises_en.json`, `exercises_ru.json`, `exercise_levels.json`.

**TrainingDay-Maui:**
- new: `Models/PreparedExercise.cs`, `Models/PreparedTemplates.cs`,
  `Resources/Images/prepared/active_age.png`, `TrainingDay.Maui.Tests/Models/PreparedTemplatesTests.cs`
- edit: `ViewModels/TrainingExerciseViewModel.cs`, `ViewModels/PreparedTrainingViewModel.cs`,
  `ViewModels/Pages/PreparedTrainingsPageViewModel.cs`, `Extensions/ConstantKeys.cs`,
  `Resources/Strings/AppResources*.resx`, `AppResources*.Designer.cs`, `TrainingDay.Maui.csproj`,
  `README.md`, `CLAUDE.md`
