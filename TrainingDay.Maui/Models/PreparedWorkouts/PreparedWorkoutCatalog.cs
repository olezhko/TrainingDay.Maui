using TrainingDay.Maui.Models.Questions;
using TrainingDay.Maui.Resources.Strings;

namespace TrainingDay.Maui.Models.PreparedWorkouts;

/// <summary>
/// The built-in workouts, in display order. To add one: an entry here, its name and description in every
/// <c>AppResources*.resx</c>, and a photo in <c>Resources/Images/prepared</c>.
/// </summary>
public static class PreparedWorkoutCatalog
{
    public static IReadOnlyList<PreparedWorkoutDefinition> Workouts { get; } =
    [
        new(nameof(AppResources.PreparedTrainingForBeginners), nameof(AppResources.PreparedInfoTrainingForBeginners), "begin.png",
            PreparedWorkoutGoal.GeneralFitness, WorkoutLevel.Beginner, Sets: 2, Minutes: 30,
            [PreparedWorkoutTarget.FullBody],
            [
                66, // Incline leg press
                37, // Machine chest press
                56, // Wide-grip lat pull-down
                6, // Seated Dumbbell Press
                74, // Lying leg curl
                16, // Biceps Cable curl
                27, // Triceps rope push-down
                43, // Crunch on the bench
            ]),

        new(nameof(AppResources.PreparedMorningWorkout), nameof(AppResources.PreparedInfoMorningWorkout), "morning.png",
            PreparedWorkoutGoal.MobilityAndRecovery, WorkoutLevel.Beginner, Sets: 2, Minutes: 15,
            [PreparedWorkoutTarget.FullBody],
            [
                140, // Shoulder Rolls
                143, // Alternating Arm Swings Up and Down
                141, // Side Bends
                139, // Standing Knee Raises
                142, // Leg Raises Backward
                84, // Bodyweight squat
                83, // Pushups
                115, // Curtsy Lunge
            ]),

        new(nameof(AppResources.PreparedFitnessString), nameof(AppResources.PreparedInfoFitness), "home.png",
            PreparedWorkoutGoal.GeneralFitness, WorkoutLevel.Intermediate, Sets: 3, Minutes: 40,
            [PreparedWorkoutTarget.FullBody],
            [
                117, // Basic Squat With Side Leg Lift
                111, // Spiderman push-up
                119, // Incline lunge
                110, // Shoulder tap push-up
                116, // Bodyweight Calf Raise
                103, // Superman
                118, // Pilates Crunch
            ]),

        new(nameof(AppResources.PreparedCardioString), nameof(AppResources.PreparedInfoCardio), "cardio.png",
            PreparedWorkoutGoal.FatLossAndCardio, WorkoutLevel.Beginner, Sets: 2, Minutes: 20,
            [],
            [
                132, // Jumping Jacks
                102, // Jump Rope
                84, // Bodyweight squat
                144, // Standing Under-knee Clap
                138, // Mountain Climber
                182, // Seated Marching
            ]),

        new(nameof(AppResources.PreparedNiceStomach), nameof(AppResources.PreparedInfoNiceStomach), "flat_stomach.png",
            PreparedWorkoutGoal.StrengthAndMuscle, WorkoutLevel.Intermediate, Sets: 4, Minutes: 40,
            [PreparedWorkoutTarget.Abdominals],
            [
                45, // Decline twisting sit-up
                46, // Kneeling cable crunch
                87, // Captain's Chair Leg Raise
                50, // Oblique Crunch
                126, // Plank (elbows)
            ]),

        new(nameof(AppResources.PreparedHomeString), nameof(AppResources.PreparedInfoHome), "home.png",
            PreparedWorkoutGoal.GeneralFitness, WorkoutLevel.Beginner, Sets: 2, Minutes: 30,
            [PreparedWorkoutTarget.FullBody],
            [
                84, // Bodyweight squat
                83, // Pushups
                148, // Glute Bridge
                115, // Curtsy Lunge
                103, // Superman
                138, // Mountain Climber
                118, // Pilates Crunch
                126, // Plank (elbows)
            ]),

        new(nameof(AppResources.PreparedWideShoulders), nameof(AppResources.PreparedInfoWideShoulders), "wide_shoulders.png",
            PreparedWorkoutGoal.StrengthAndMuscle, WorkoutLevel.Intermediate, Sets: 4, Minutes: 50,
            [PreparedWorkoutTarget.Shoulders],
            [
                5, // Barbell Shoulder Press
                6, // Seated Dumbbell Press
                8, // Standing Dumbbell Side Lateral Raise
                11, // Reverse Machine Flyes
                3, // Upright Barbell Row
            ]),

        new(nameof(AppResources.PreparedBackReady), nameof(AppResources.PreparedInfoBackReady), "back.png",
            PreparedWorkoutGoal.StrengthAndMuscle, WorkoutLevel.Advanced, Sets: 4, Minutes: 60,
            [PreparedWorkoutTarget.Back],
            [
                51, // Pull-up
                52, // Bent Over Barbell Row
                56, // Wide-grip lat pull-down
                58, // Seated Cable Rows
                10, // Dumbbell bent-over lateral raise
                73, // Hyperextension
            ]),

        new(nameof(AppResources.PreparedMaximumUpperBody), nameof(AppResources.PreparedInfoMaximumUpperBody), "up.png",
            PreparedWorkoutGoal.StrengthAndMuscle, WorkoutLevel.Advanced, Sets: 4, Minutes: 60,
            [PreparedWorkoutTarget.Chest, PreparedWorkoutTarget.Back, PreparedWorkoutTarget.Shoulders, PreparedWorkoutTarget.Arms],
            [
                31, // Barbell bench press
                56, // Wide-grip lat pull-down
                6, // Seated Dumbbell Press
                52, // Bent Over Barbell Row
                89, // Dumbbell curl
                27, // Triceps rope push-down
            ]),

        new(nameof(AppResources.PreparedArmsStrength), nameof(AppResources.PreparedInfoArmsStrength), "arms.png",
            PreparedWorkoutGoal.StrengthAndMuscle, WorkoutLevel.Intermediate, Sets: 4, Minutes: 60,
            [PreparedWorkoutTarget.Arms],
            [
                22, // Close-grip barbell bench press
                13, // Wide-Grip Standing Barbell Curl
                27, // Triceps rope push-down
                16, // Biceps Cable curl
                23, // Bench dip
                14, // Hammer Curls
            ]),

        new(nameof(AppResources.PreparedFootTraining), nameof(AppResources.PreparedInfoFootTraining), "legs_and_glutes.png",
            PreparedWorkoutGoal.StrengthAndMuscle, WorkoutLevel.Advanced, Sets: 4, Minutes: 60,
            [PreparedWorkoutTarget.Legs],
            [
                62, // Barbell squat
                72, // Barbell Romanian deadlift
                66, // Incline leg press
                74, // Lying leg curl
                69, // Leg extension
                77, // Machine standing calf raise
            ]),

        new(nameof(AppResources.PreparedBicepsTricepsSuperSet), nameof(AppResources.PreparedInfoBicepsTricepsSuperSet), "biceps_triceps.png",
            PreparedWorkoutGoal.StrengthAndMuscle, WorkoutLevel.Intermediate, Sets: 4, Minutes: 60,
            [PreparedWorkoutTarget.Arms],
            [
                13, // Wide-Grip Standing Barbell Curl
                22, // Close-grip barbell bench press
                18, // Concentration biceps curl
                24, // EZ Bar Skull Crusher
                14, // Hammer Curls
                27, // Triceps rope push-down
            ])
        {
            SuperSets = [[13, 22], [18, 24], [14, 27]],
        },

        new(nameof(AppResources.PreparedBarbellStrength), nameof(AppResources.PreparedInfoBarbellStrength), "barbell_strength.png",
            PreparedWorkoutGoal.StrengthAndMuscle, WorkoutLevel.Advanced, Sets: 5, Minutes: 60,
            [PreparedWorkoutTarget.FullBody],
            [
                62, // Barbell squat
                31, // Barbell bench press
                52, // Bent Over Barbell Row
                4, // Standing barbell Press
            ]),

        new(nameof(AppResources.PreparedPushDay), nameof(AppResources.PreparedInfoPushDay), "push_day.png",
            PreparedWorkoutGoal.StrengthAndMuscle, WorkoutLevel.Intermediate, Sets: 4, Minutes: 50,
            [PreparedWorkoutTarget.Chest, PreparedWorkoutTarget.Shoulders, PreparedWorkoutTarget.Arms],
            [
                31, // Barbell bench press
                145, // Incline Dumbbell Bench Press
                5, // Barbell Shoulder Press
                8, // Standing Dumbbell Side Lateral Raise
                27, // Triceps rope push-down
            ]),

        new(nameof(AppResources.PreparedPullDay), nameof(AppResources.PreparedInfoPullDay), "pull_day.png",
            PreparedWorkoutGoal.StrengthAndMuscle, WorkoutLevel.Intermediate, Sets: 4, Minutes: 60,
            [PreparedWorkoutTarget.Back, PreparedWorkoutTarget.Arms],
            [
                153, // Chin-up
                52, // Bent Over Barbell Row
                58, // Seated Cable Rows
                154, // Face Pull
                13, // Wide-Grip Standing Barbell Curl
                14, // Hammer Curls
            ]),

        new(nameof(AppResources.PreparedChest), nameof(AppResources.PreparedInfoChest), "chest.png",
            PreparedWorkoutGoal.StrengthAndMuscle, WorkoutLevel.Intermediate, Sets: 4, Minutes: 50,
            [PreparedWorkoutTarget.Chest],
            [
                31, // Barbell bench press
                145, // Incline Dumbbell Bench Press
                123, // Hammer Strength Bench Press
                40, // Machine fly
                41, // Cable Crossover
            ]),

        new(nameof(AppResources.PreparedGlutesGym), nameof(AppResources.PreparedInfoGlutesGym), "glutes_gym.png",
            PreparedWorkoutGoal.StrengthAndMuscle, WorkoutLevel.Intermediate, Sets: 4, Minutes: 50,
            [PreparedWorkoutTarget.Legs],
            [
                147, // Barbell Hip Thrust
                149, // Bulgarian Split Squat
                72, // Barbell Romanian deadlift
                73, // Hyperextension
                125, // Machine seated hip abduction
            ]),

        new(nameof(AppResources.PreparedMachinesFullBody), nameof(AppResources.PreparedInfoMachinesFullBody), "machines_full_body.png",
            PreparedWorkoutGoal.GeneralFitness, WorkoutLevel.Beginner, Sets: 2, Minutes: 30,
            [PreparedWorkoutTarget.FullBody],
            [
                66, // Incline leg press
                37, // Machine chest press
                100, // Machine Lat Pulldown
                58, // Seated Cable Rows
                76, // Seated leg curl
                136, // Seated triceps machine press
                73, // Hyperextension
            ]),

        new(nameof(AppResources.PreparedDumbbellsFullBody), nameof(AppResources.PreparedInfoDumbbellsFullBody), "dumbbells_full_body.png",
            PreparedWorkoutGoal.GeneralFitness, WorkoutLevel.Beginner, Sets: 2, Minutes: 25,
            [PreparedWorkoutTarget.FullBody],
            [
                146, // Dumbbell Goblet Squat
                131, // Bent-over two-arm dumbbell row
                83, // Pushups
                8, // Standing Dumbbell Side Lateral Raise
                85, // Dumbbell rear lunge
                89, // Dumbbell curl
                126, // Plank (elbows)
            ]),

        new(nameof(AppResources.PreparedDumbbellsUpperBody), nameof(AppResources.PreparedInfoDumbbellsUpperBody), "dumbbells_upper_body.png",
            PreparedWorkoutGoal.StrengthAndMuscle, WorkoutLevel.Intermediate, Sets: 4, Minutes: 60,
            [PreparedWorkoutTarget.Chest, PreparedWorkoutTarget.Back, PreparedWorkoutTarget.Shoulders, PreparedWorkoutTarget.Arms],
            [
                34, // Dumbbell Bench Press
                55, // One-Arm Dumbbell Row
                6, // Seated Dumbbell Press
                38, // Dumbbell Flyes
                20, // Dumbbell Standing Biceps Curl
                29, // Dumbbell One-Arm Triceps
            ]),

        new(nameof(AppResources.PreparedBandFullBody), nameof(AppResources.PreparedInfoBandFullBody), "band_full_body.png",
            PreparedWorkoutGoal.GeneralFitness, WorkoutLevel.Beginner, Sets: 2, Minutes: 30,
            [PreparedWorkoutTarget.FullBody],
            [
                171, // Resistance Band Squat
                163, // Resistance Band Chest Press
                161, // Resistance Band Bent-Over Row
                165, // Resistance Band Overhead Press
                175, // Resistance Band Romanian Deadlift
                168, // Resistance Band Biceps Curl
                170, // Resistance Band Triceps Pushdown
            ]),

        new(nameof(AppResources.PreparedBandGlutes), nameof(AppResources.PreparedInfoBandGlutes), "band_glutes.png",
            PreparedWorkoutGoal.StrengthAndMuscle, WorkoutLevel.Beginner, Sets: 3, Minutes: 40,
            [PreparedWorkoutTarget.Legs],
            [
                171, // Resistance Band Squat
                172, // Banded Glute Bridge
                173, // Banded Lateral Walk
                174, // Banded Clamshell
                176, // Resistance Band Glute Kickback
            ]),

        new(nameof(AppResources.PreparedHomeGlutes), nameof(AppResources.PreparedInfoHomeGlutes), "home_glutes.png",
            PreparedWorkoutGoal.GeneralFitness, WorkoutLevel.Beginner, Sets: 2, Minutes: 25,
            [PreparedWorkoutTarget.Legs],
            [
                84, // Bodyweight squat
                148, // Glute Bridge
                115, // Curtsy Lunge
                119, // Incline lunge
                142, // Leg Raises Backward
                184, // Standing Side Leg Raise
            ]),

        new(nameof(AppResources.PreparedHomeAbs), nameof(AppResources.PreparedInfoHomeAbs), "home_abs.png",
            PreparedWorkoutGoal.GeneralFitness, WorkoutLevel.Beginner, Sets: 2, Minutes: 20,
            [PreparedWorkoutTarget.Abdominals],
            [
                118, // Pilates Crunch
                156, // Russian Twist
                157, // Dead Bug
                47, // Reverse crunch
                137, // Bicycle Crunch on Forearms
                98, // Side plank
                126, // Plank (elbows)
            ]),

        new(nameof(AppResources.PreparedHiit), nameof(AppResources.PreparedInfoHiit), "hiit.png",
            PreparedWorkoutGoal.FatLossAndCardio, WorkoutLevel.Advanced, Sets: 3, Minutes: 20,
            [],
            [
                132, // Jumping Jacks
                133, // Jump squat
                138, // Mountain Climber
                135, // Jump Up Burpee
                134, // Jumping Lunges
            ]),

        new(nameof(AppResources.PreparedCardioMachines), nameof(AppResources.PreparedInfoCardioMachines), "cardio_machines.png",
            PreparedWorkoutGoal.FatLossAndCardio, WorkoutLevel.Beginner, Sets: 2, Minutes: 30,
            [],
            [
                92, // Exercise bike
                127, // Elliptical machine
                97, // Rowing Machine (Indoor Rower)
            ]),

        new(nameof(AppResources.PreparedStreetWorkout), nameof(AppResources.PreparedInfoStreetWorkout), "street_workout.png",
            PreparedWorkoutGoal.StrengthAndMuscle, WorkoutLevel.Advanced, Sets: 4, Minutes: 60,
            [PreparedWorkoutTarget.FullBody],
            [
                51, // Pull-up
                153, // Chin-up
                83, // Pushups
                109, // One-leg push-up
                48, // Hanging leg and hip raise
                84, // Bodyweight squat
            ]),

        new(nameof(AppResources.PreparedGentleStart), nameof(AppResources.PreparedInfoGentleStart), "gentle_start.png",
            PreparedWorkoutGoal.MobilityAndRecovery, WorkoutLevel.Beginner, Sets: 2, Minutes: 15,
            [PreparedWorkoutTarget.FullBody],
            [
                182, // Seated Marching
                180, // Chair Sit-to-Stand
                181, // Wall Push-up
                183, // Seated Knee Extension
                184, // Standing Side Leg Raise
                185, // Toe Raises
                186, // Heel-to-Toe Walk
                187, // Single-Leg Stand
            ]),

        new(nameof(AppResources.PreparedStretch), nameof(AppResources.PreparedInfoStretch), "stretch.png",
            PreparedWorkoutGoal.MobilityAndRecovery, WorkoutLevel.Beginner, Sets: 2, Minutes: 10,
            [],
            [
                140, // Shoulder Rolls
                143, // Alternating Arm Swings Up and Down
                141, // Side Bends
                99, // Forward Fold
                188, // Seated Hamstring Stretch
                189, // Standing Calf Stretch at Wall
            ]),

        new(nameof(AppResources.PreparedCorePosture), nameof(AppResources.PreparedInfoCorePosture), "core_posture.png",
            PreparedWorkoutGoal.MobilityAndRecovery, WorkoutLevel.Beginner, Sets: 2, Minutes: 10,
            [PreparedWorkoutTarget.Abdominals, PreparedWorkoutTarget.Back],
            [
                157, // Dead Bug
                158, // Bird Dog
                148, // Glute Bridge
                103, // Superman
                96, // Prone Shoulder W-Raise
                98, // Side plank
            ]),
    ];
}
