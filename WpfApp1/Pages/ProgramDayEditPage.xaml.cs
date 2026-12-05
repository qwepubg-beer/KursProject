using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Data.Entity;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using WpfApp1.res;

namespace WpfApp1.Pages
{
    /// <summary>
    /// Логика взаимодействия для ProgramDayEditPage.xaml
    /// </summary>
    public partial class ProgramDayEditPage : Page
    {
        private readonly int _dayId;
        private readonly KursEntities _ctx = new KursEntities();
        private ProgramDays _day;
        private ObservableCollection<ProgramExercises> _rows;

        /// <summary>Список всех упражнений для ComboBox. Биндится в XAML.</summary>
        public List<Exercises> ExerciseList { get; private set; }

        public ProgramDayEditPage(int dayId)
        {
            InitializeComponent();
            _dayId = dayId;
            ExerciseList = Core.kursEntities.Exercises.OrderBy(x => x.Name).ToList();

            LoadDay();
        }

        private void LoadDay()
        {
            _day = _ctx.ProgramDays
                .Include(d => d.ProgramExercises)
                .Include("ProgramExercises.Exercises")
                .FirstOrDefault(d => d.ProgramDayId == _dayId);

            if (_day == null)
            {
                MessageBox.Show("Тренировочный день не найден.");
                NavigationService?.GoBack();
                return;
            }

            TxtHeader.Text = $"Редактирование: день {_day.DayNumber}"
                              + (string.IsNullOrWhiteSpace(_day.DayTitle) ? "" : " — " + _day.DayTitle);
            TxtDayNumber.Text = _day.DayNumber.ToString();
            TxtDayTitle.Text = _day.DayTitle;

            InitWeekDayCombo(_day.WeekDay);

            _rows = new ObservableCollection<ProgramExercises>(
                _day.ProgramExercises.OrderBy(e => e.OrderIndex));
            DgExercises.ItemsSource = _rows;
        }

        private void InitWeekDayCombo(byte? value)
        {
            CmbWeekDay.Items.Clear();
            CmbWeekDay.Items.Add("—");
            CmbWeekDay.Items.Add("Пн");
            CmbWeekDay.Items.Add("Вт");
            CmbWeekDay.Items.Add("Ср");
            CmbWeekDay.Items.Add("Чт");
            CmbWeekDay.Items.Add("Пт");
            CmbWeekDay.Items.Add("Сб");
            CmbWeekDay.Items.Add("Вс");
            CmbWeekDay.SelectedIndex = value.HasValue && value.Value >= 1 && value.Value <= 7
                ? value.Value
                : 0;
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
            _day.ProgramExercises.Add(ex); // EF6 сам пометит как Added (day уже в контексте)
            DgExercises.ScrollIntoView(ex);
        }

        private void DeleteExercise_Click(object sender, RoutedEventArgs e)
        {
            if (!(sender is Button btn) || !(btn.Tag is ProgramExercises ex)) return;

            _rows.Remove(ex);
            _day.ProgramExercises.Remove(ex);

            if (ex.ProgramExerciseId > 0)
            {
                _ctx.ProgramExercises.Remove(ex);
            }
            else if (_ctx.Entry(ex).State == EntityState.Added)
            {
                _ctx.Entry(ex).State = EntityState.Detached;
            }
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (!byte.TryParse(TxtDayNumber.Text, out var dayNumber))
            {
                MessageBox.Show("Номер дня должен быть целым числом 0..255.");
                return;
            }

            try
            {
                _day.DayNumber = dayNumber;
                _day.DayTitle = TxtDayTitle.Text;
                _day.WeekDay = CmbWeekDay.SelectedIndex > 0
                    ? (byte?)CmbWeekDay.SelectedIndex
                    : null;
                short i = 1;
                foreach (var ex in _rows.OrderBy(r => r.OrderIndex).ToList())
                    ex.OrderIndex = i++;
                _ctx.SaveChanges();
                MessageBox.Show("Изменения сохранены.");
                NavigationService?.GoBack();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка сохранения: " + ex.Message);
            }
        }
    }
}
