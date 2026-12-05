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
            Reps.HasValue ? $"{Sets} × {Reps}" : $"{Sets} подходов";

        [NotMapped]
        public string WeightDisplay =>
            WeightKg.HasValue ? WeightKg.Value.ToString("0.##") + " кг" : "—";

        [NotMapped]
        public string RestDisplay =>
            RestSeconds.HasValue ? RestSeconds.Value + " с" : "—";
    }
}
