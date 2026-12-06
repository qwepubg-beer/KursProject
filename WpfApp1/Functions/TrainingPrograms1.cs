using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
namespace WpfApp1
{
    public partial class TrainingPrograms
    {
        /// <summary>Дни программы, отсортированные по номеру (для биндинга).</summary>
        [NotMapped]
        public IEnumerable<ProgramDays> SortedDays => ProgramDays == null? Enumerable.Empty<ProgramDays>(): ProgramDays.OrderBy(d => d.DayNumber);
    }

    public partial class ProgramDays
    {
        /// <summary>Заголовок дня: "День 1" или "День 1 — Название".</summary>
        [NotMapped]
        public string DisplayTitle =>
            string.IsNullOrWhiteSpace(DayTitle)
                ? $"День {DayNumber}"
                : $"День {DayNumber} — {DayTitle}";

        /// <summary>Упражнения дня, отсортированные по OrderIndex.</summary>
        [NotMapped]
        public IEnumerable<ProgramExercises> SortedExercises =>
            ProgramExercises == null
                ? Enumerable.Empty<ProgramExercises>()
                : ProgramExercises.OrderBy(e => e.OrderIndex);

        [NotMapped]
        public bool HasExercises =>
            ProgramExercises != null && ProgramExercises.Count > 0;
    }

    public partial class ProgramExercises
    {
        [NotMapped]
        public string ExerciseName =>
            Exercises?.Name ?? "(не выбрано)";

        /// <summary>"3 × 10" или "3 подходов".</summary>
        [NotMapped]
        public string SetsReps =>
           $"{Sets} × {Reps}";

        [NotMapped]
        public string WeightDisplay =>
            PersentOfOneRepMax.HasValue ? PersentOfOneRepMax.Value.ToString("0.##") + "%" : "—";

        [NotMapped]
        public string RestDisplay =>
            RestSeconds.HasValue ? RestSeconds.Value + " с" : "—";
    }
    public partial class NutritionTargets
    {
        /// <summary>Действует ли цель сегодня. ValidTo == null — бессрочно.</summary>
        [NotMapped]
        public bool IsActive =>
            ValidFrom.Date <= DateTime.Today &&
            (!ValidTo.HasValue || DateTime.Today <= ValidTo.Value.Date);

        [NotMapped]
        public string PeriodDisplay =>
            ValidFrom.ToString("dd.MM.yyyy") + " — " +
            (ValidTo.HasValue ? ValidTo.Value.ToString("dd.MM.yyyy") : "бессрочно");

        [NotMapped]
        public string MacrosDisplay =>
            $"Б {ProteinTargetG} / Ж {FatTargetG} / У {CarbsTargetG}";

        /// <summary>Ккал, вычисленные из БЖУ (белок 4, жир 9, углеводы 4).</summary>
        [NotMapped]
        public int CalculatedCalories =>
            ProteinTargetG * 4 + FatTargetG * 9 + CarbsTargetG * 4;

        [NotMapped]
        public string KcalDisplay => CalculatedCalories + " ккал";
    }
    public partial class Foods
    {
        [NotMapped]
        public double Calories =>ProteinG * 4 + FatG * 9 + CarbsG * 4;
    }
    public partial class Meal_Foods
    {
        [NotMapped]
        public string FoodName => Foods.Name;

        [NotMapped]
        public double CaloriesDisplay => ((WeightInG ?? 0) / 100.0) * (Foods?.Calories ?? 0);
    }

}
