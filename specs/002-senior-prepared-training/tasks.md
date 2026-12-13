# Tasks 002 — Prepared Training for Older Adults (60+)

| | |
|---|---|
| **Spec** | [`spec.md`](spec.md) v1.1 |
| **Plan** | [`plan.md`](plan.md) |
| **Created** | 2026-12-12 |
| **Progress** | See *Status log* at the end |

**Legend:**
- `[P]` = can run in parallel with the other `[P]` tasks in the same phase.
- **Depends** = these tasks must be finished first.
- Section references (§) point to `plan.md`.

Every task ends with a **Done when** line. A task is done only when that line holds.

---

## Phase 0 — Setup

- [ ] **T001** Reserve CodeNums 180–189 in the server admin exercise editor (or confirm with the team
  that nobody else is adding exercises), so nobody else takes them.
  **Done when:** the editor's last code is still 179, and nobody else plans to add exercises until
  T301 is done.

- [x] **T002** Create branches: `feature/002-active-age` in both TrainingDay-Core and
  TrainingDay-Maui.
  **Done when:** both branches exist; `dotnet build TrainingDay.Maui.sln` passes on them.

- [x] **T003** Spike: can `TrainingDay.Maui.Tests` load Common's embedded resources
  (`ResourceExtension.LoadResourceAsync<BaseExercise>("exercises", "en")`)? See plan §5.
  **Done when:** a throwaway test either loads all 176 exercises, or the fallback (read the JSON from
  `../TrainingDay-Core/TrainingDay.Common/Resources/`) is chosen and noted in this file.

---

## Phase 1 — Library content (TrainingDay-Core / Common) · plan §2

**Depends:** T001, T002

- [x] **T101** [P] Write en text for 180–185 (reps exercises): Name, StartPosition, Execution (as
  steps), Advice (support point + most common mistake). Use the tags and muscles from the table in
  plan §2.1. Append to `exercises_en.json`.
  **Done when:** the JSON parses and the 6 entries are present with `DifficultLevel` 1.

- [x] **T102** [P] Write en text for 186–189 (time exercises). Execution includes the per-leg timing
  ("Hold 20 seconds, switch legs, repeat"; "30 seconds each leg"). Append to `exercises_en.json`.
  **Done when:** the JSON parses and the 4 entries are present with `ExerciseByTime`; 188 and 189 also
  have `Flexibility`.

- [x] **T103** Translate 180–189 to ru in `exercises_ru.json`, with the same CodeNum, tags and muscles.
  **Depends:** T101, T102.
  **Done when:** the JSON parses; 180–189 have non-empty ru texts.

- [x] **T104** [P] Add `exercise_levels.json` entries for 180–189 using the values in plan §2.2:
  - reps 8 / 12 / 15;
  - balance 30 / 60 / 90 s;
  - stretch 30 / 45 / 60 s;
  - no `Weight` key.

  **Done when:** the JSON parses; 10 new entries.

- [ ] **T105** Safety review of the en + ru texts by the reviewer the owner picks (spec Q6).
  **Depends:** T103.
  **Done when:** the reviewer has approved the texts, or their changes are applied.

- [ ] **T106** Open a PR in TrainingDay-Core with T101–T105.
  **Done when:** the PR is open and the Common project builds.

---

## Phase 2 — App (TrainingDay-Maui) · plan §4

**Depends:** T002. Work against the local Common branch from Phase 1. The tests in T210–T212 need
T101–T104.

### Model & view model

- [x] **T201** [P] Add `Models/PreparedExercise.cs`:
  `public sealed record PreparedExercise(int CodeNum, int Sets = 0, int Repetitions = 0, TimeSpan? Time = null);`
  with an XML doc comment. Per CLAUDE.md this is a record, not a tuple.
  **Done when:** it builds.

- [x] **T202** Add `Models/PreparedTemplates.cs` with `ActiveAgeKey` and the `ActiveAge` list: 15
  items, in the order and with the values of plan §4.1.
  **Depends:** T201.
  **Done when:** it builds; no `using` of Views / Controls / ViewModels.

- [x] **T203** Add the `TrainingExerciseViewModel.Create(ExerciseEntity, PreparedExercise)` overload
  (plan §4.2), including the fallback when the defaults don't match the exercise type.
  **Depends:** T201.
  **Done when:** it builds; the existing `Create(ExerciseEntity)` is unchanged.

- [x] **T204** [P] Add `Key` and `SafetyNote` (`string?`, `init`) to `PreparedTrainingViewModel`.
  **Done when:** it builds.

- [x] **T205** In `PreparedTrainingsPageViewModel`:
  1. add `GetExercisesByTemplate(...)`, which looks exercises up by CodeNum in a dictionary and skips
     missing ones;
  2. give `CreatePreparedTraining(...)` optional `key` / `safetyNote` parameters;
  3. insert the "Active Age 60+" card right after `preparedTrainingForBeginners`.

  **Depends:** T202, T203, T204, T207, T208.
  **Done when:** the page shows 13 cards and the new card is second.

- [x] **T206** In `ItemSelected`:
  1. if `SafetyNote` is set, show `MessageManager.DisplayAlert(ActiveAgeSafetyTitle, SafetyNote, GotItString)`
     **before** `CreateTraining`;
  2. after saving, add `LoggingService.TrackEvent(... Key ?? Name)` for all templates.

  **Depends:** T205.
  **Done when:** tapping the new card shows the dialog, and other cards behave as before.

### Constants, strings, assets

- [x] **T207** [P] Change `ConstantKeys.ExerciseMaxCodeNum` from 179 to **189**.
  **Done when:** it builds.

- [x] **T208** [P] Add the strings `PreparedActiveAge`, `ActiveAgeSafetyTitle` and
  `ActiveAgeSafetyNote` to all 5 `AppResources*.resx` files, plus the hand-maintained
  `AppResources*.Designer.cs` files (plan §4.5).
  - Names: "Active Age 60+" / «Активное долголетие 60+» / „Aktiv ab 60" / "Activo 60+" / "Ativo 60+".
  - The safety note has the 4 points from spec US-3, in all 5 languages.

  **Done when:** it builds, and `AppResources.PreparedActiveAge` resolves in each culture.

- [ ] **T209** [P] Create `Resources/Images/prepared/active_age.png`: same size and style as the other
  `prepared/*.png`, showing an older person with a chair, calm and not gym-like. Add it as an
  `EmbeddedResource` in `TrainingDay.Maui.csproj`.
  **Done when:** the image shows on the card (checked in T401).

### Tests · plan §5

- [x] **T210** [P] `TrainingDay.Maui.Tests/Models/PreparedTemplatesTests.cs`:
  - `ActiveAge_AllCodeNumsExistInLibrary`
  - `ActiveAge_AllCodeNumsWithinMax`
  - `ActiveAge_DefaultsMatchExerciseType`
  - `ActiveAge_NoUnsafeExercises` (the spec §4.2 exclusion list, plus no Barbell / Machine / Dumbbell /
    Bench tags)

  Use the resource-loading approach chosen in T003.
  **Depends:** T003, T202, T207, T101–T104.

- [x] **T211** [P] Library content tests: `NewExercises_ExistInEnAndRu` (non-empty text in all three
  sections) and `NewExercises_HaveLevels`.
  **Depends:** T003, T103, T104.

- [x] **T212** [P] `TrainingDay.Maui.Tests/ViewModels/TrainingExerciseViewModelCreateTests.cs`:
  - `Create_WithRepsDefaults_SetsSetsAndReps`
  - `Create_WithTimeDefaults_SetsTime` (including a `WeightAndRepsString` round-trip through
    `TrainingExerciseMapper.ToEntity`)
  - `Create_WithMismatchedDefaults_FallsBack`

  **Depends:** T203.

- [ ] **T213** Run `dotnet test TrainingDay.Maui.Tests/TrainingDay.Maui.Tests.csproj`.
  **Depends:** T210–T212.
  **Done when:** all tests pass, the old ones included.

### Docs · plan §4.7

- [x] **T214** [P] `README.md`: add the "Active Age 60+" template to the feature list: chair and wall
  only, balance block, safety note.

- [x] **T215** [P] `CLAUDE.md` → **PreparedTrainingsPage**:
  - change "12 built-in templates" to 13 and list Active Age 60+;
  - add a line on `PreparedExercise` / `PreparedTemplates` (per-exercise starting values) and the
    safety note.

- [ ] **T216** Open a PR in TrainingDay-Maui with T201–T215, linking the Core PR (T106).
  **Depends:** T213, T214, T215.

---

## Phase 3 — Server assets · plan §3

**Depends:** T105 (final names and texts). Can run in parallel with Phase 2.

- [ ] **T301** Add exercises 180–189 in the admin exercise editor with the same CodeNum, names, tags
  and muscles as in Common.
  **Done when:** the editor's last code is 189.

- [ ] **T302** [P] Create 10 exercise images (`.jpg`), matching the size and style of the existing
  `exercise_images/*.jpg`. Each one clearly shows the chair or wall.

- [ ] **T303** Upload the images through the `ExercisesController` admin image endpoint
  (`CodeNum` + `ImageFile`).
  **Depends:** T302.
  **Done when:** `GET {ApiBaseUrl}/exercise_images/180.jpg` … `189.jpg` all return 200.

---

## Phase 4 — Verification & release

- [ ] **T401** Manual check on Android **and** iOS (plan §5 checklist):
  1. fresh install → the card is second and shows its image;
  2. tap the card → safety dialog → Got it → the training has 15 exercises with the spec §5 values;
  3. exercises 180–189 show text and images, in en and ru;
  4. an upgrade install with existing data → the new exercises appear in `ExerciseListPage`, and
     existing trainings are unchanged;
  5. run the workout through `TrainingImplementPage`; the timed exercises count down 1 min.

  **Depends:** T216, T303.

- [ ] **T402** Merge the Core PR (T106), then the Maui PR (T216).
  **Depends:** T401.

- [ ] **T403** Release the app.
  **Depends:** T402, T303.
  **Done when:** the release is published, and the `Prepared training added active_age_60` event shows up
  in analytics.

- [ ] **T404** Two weeks after release, check the success metrics in spec §7: how often the template is
  picked compared with the median of the other templates, and the share of users who start it within
  7 days. Note the result in `spec.md`.

---

## Dependency overview

```
T001 ─┐
T002 ─┼─► Phase 1 (T101,T102 ─► T103 ─► T105 ─► T106)      T104 ─┐
      │                                    └─► Phase 3 (T301, T302 ─► T303)
      └─► Phase 2 (T201 ─► T202,T203; T204,T207,T208 ─► T205 ─► T206)
                   T003 + content ─► T210,T211;  T203 ─► T212 ─► T213 ─► T216
T216 + T303 ─► T401 ─► T402 ─► T403 ─► T404
```

**Fastest path:**
1. T001–T003.
2. Run T101/T102/T104 and T201/T204/T207/T208/T209 in parallel.
3. T103 → T105, and T302 in parallel.
4. Then the rest.

---

## Status log

**2026-12-12, session 1**
- **T001 (partial):** the public API (`GET /api/exercises?codeNum=…`) returns 404 for 180–190, and
  `exercise_images/180.jpg` isn't deployed, so the numbers are free on the server. Still to do:
  reserve them in the admin editor. Note: Core has an **uncommitted local
  `wwwroot/exercise_images/180.jpg`** showing a machine shoulder press, an older draft. T303 will
  replace it with Chair Sit-to-Stand. Delete or rename the draft if that exercise is still planned.
- **T002:** branch `feature/002-active-age` created in both repos. Unrelated uncommitted changes in both
  repos were left untouched.
- **T003:** the test project targets `net10.0-android;net10.0-ios`. It **builds**, but `dotnet test`
  can't run on Windows ("framework Microsoft.Android not found" for testhost). This was already the
  case before this work and affects all existing tests. The new tests use
  `ResourceExtension.LoadResourceAsync` (Common's embedded resources), which works in any host that can
  run the tests. Until the test project gets a runnable target (e.g. a plain `net10.0` TFM), the same
  data checks were run with a script against the JSON files: all pass.
- **T101–T104:** done; texts are a draft until **T105** (safety review).
- **T201–T208, T214, T215:** done; `dotnet build` (android) has 0 errors.
- **T209:** open. The csproj entry is **not** added yet, because adding it before the PNG exists would
  break the build. Until then the card shows no image (`ImageSource.FromResource` of a missing resource).
- **T210–T212:** written and compiling (12 tests). **T213** is blocked by the T003 finding.
- Open, and needs the owner: T001 (editor), T105, T106/T216 (PRs), T209, T301–T303, T401–T404.
