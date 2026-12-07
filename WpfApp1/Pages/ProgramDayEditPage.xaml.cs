using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Navigation;
using WpfApp1.Functions;
using WpfApp1.res;

namespace WpfApp1.Pages
{
    public partial class ProgramDayEditPage : Page, ITrackChanges
    {
        private readonly int _dayId;
        private readonly int _programmId;
        private ProgramDays _day;
        private ObservableCollection<ProgramExercises> _rows;
        private bool _isNew;

        public List<Exercises> ExerciseList { get; private set; }

        public ProgramDayEditPage(int dayId, int programmId)
        {
            InitializeComponent();
            _dayId = dayId;
            _programmId = programmId;
            _isNew = (dayId == 0);

            ExerciseList = Core.kursEntities.Exercises.OrderBy(x => x.Name).ToList();

            if (_isNew)
            {
                SetupNewDay();
            }
            else
            {
                LoadDay();
            }
        }

        private void SetupNewDay()
        {
            _day = new ProgramDays
            {
                ProgramId = _programmId,
                DayNumber = 1,
                DayTitle = ""
            };

            Core.kursEntities.ProgramDays.Add(_day);

            TxtHeader.Text = "Создание нового дня";
            TxtDayNumber.Text = _day.DayNumber.ToString();
            TxtDayTitle.Text = _day.DayTitle;

            _rows = new ObservableCollection<ProgramExercises>();
            DgExercises.ItemsSource = _rows;
        }

        private void LoadDay()
        {
            _day = Core.kursEntities.ProgramDays
                .Include(d => d.ProgramExercises)
                .Include("ProgramExercises.Exercises")
                .FirstOrDefault(d => d.ProgramDayId == _dayId);

            if (_day == null)
            {
                MessageBox.Show("Тренировочный день не найден.");
                NavigationService?.GoBack();
                return;
            }

            TxtHeader.Text = $"Редактирование: день {_day.DayNumber}" + (string.IsNullOrWhiteSpace(_day.DayTitle) ? "" : " — " + _day.DayTitle);
            TxtDayNumber.Text = _day.DayNumber.ToString();
            TxtDayTitle.Text = _day.DayTitle;

            _rows = new ObservableCollection<ProgramExercises>(_day.ProgramExercises.OrderBy(e => e.OrderIndex));
            DgExercises.ItemsSource = _rows;
        }

        private void AddExercise_Click(object sender, RoutedEventArgs e)
        {
            var ex = new ProgramExercises
            {
                ProgramDayId = _day.ProgramDayId,
                OrderIndex = (short)(_rows.Count + 1),
                Sets = 3,
                Reps = 10
            };

            _rows.Add(ex);
            _day.ProgramExercises.Add(ex);
            DgExercises.ScrollIntoView(ex);
        }

        private void DeleteExercise_Click(object sender, RoutedEventArgs e)
        {
            if (!(sender is Button btn) || !(btn.Tag is ProgramExercises ex)) return;

            _rows.Remove(ex);
            _day.ProgramExercises.Remove(ex);

            if (ex.ProgramExerciseId > 0)
            {
                Core.kursEntities.ProgramExercises.Remove(ex);
            }
            else if (Core.kursEntities.Entry(ex).State == EntityState.Added)
            {
                Core.kursEntities.Entry(ex).State = EntityState.Detached;
            }
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (!byte.TryParse(TxtDayNumber.Text, out var dayNumber))
            {
                MessageBox.Show("Номер дня должен быть целым числом от 0 до 255.");
                return;
            }

            try
            {
                _day.DayNumber = dayNumber;
                _day.DayTitle = TxtDayTitle.Text;

                short i = 1;
                foreach (var ex in _rows.OrderBy(r => r.OrderIndex).ToList())
                    ex.OrderIndex = i++;

                Core.kursEntities.SaveChanges();
                MessageBox.Show("Изменения сохранены.");
                NavigationService?.GoBack();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка сохранения: " + ex.Message);
            }
        }

        // ================= ITrackChanges =================
        public bool HasUnsavedChanges()
        {
            // Если это новый день и в нем ничего не заполнено, не считаем это изменением
            if (_isNew && _rows.Count == 0 && string.IsNullOrWhiteSpace(TxtDayTitle.Text) && TxtDayNumber.Text == "1")
                return false;

            if (TxtDayNumber.Text != _day.DayNumber.ToString()) return true;
            if ((TxtDayTitle.Text ?? "") != (_day.DayTitle ?? "")) return true;

            // Проверяем, есть ли добавленные или измененные упражнения
            foreach (var ex in _rows)
            {
                var state = Core.kursEntities.Entry(ex).State;
                if (state == EntityState.Added || state == EntityState.Modified) return true;
            }

            // Проверяем, были ли удалены упражнения (они удалены из коллекции, но висят в ChangeTracker как Deleted)
            var hasDeleted = Core.kursEntities.ChangeTracker.Entries<ProgramExercises>()
                .Any(e => e.State == EntityState.Deleted && e.Entity.ProgramDayId == _day.ProgramDayId);
            if (hasDeleted) return true;

            return false;
        }
    }
}