using System;
using System.Collections.Generic;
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
    /// Логика взаимодействия для MainPage.xaml
    /// </summary>
    public partial class MainPage : Page
    {
        public MainPage()
        {
            InitializeComponent();
            Loaded += MainPage_Loaded;
        }

        private void MainPage_Loaded(object sender, RoutedEventArgs e)
        {
            if (Core.user == null) return;

            LoadMeals();
            LoadWorkout();
            LoadNutrition();
            LoadDayInfo();
        }

        // ================== 1. Продукты ==================
        private void LoadMeals()
        {
            var todayStart = DateTime.Today;
            var tomorrowStart = todayStart.AddDays(1);

            var items = Core.kursEntities.Meal_Foods
                .Include("Foods")
                .Where(mf => mf.Meal.ClientID == Core.user.UserId
                          && mf.Meal.Date >= todayStart
                          && mf.Meal.Date < tomorrowStart)
                .ToList();

            ProductMeal.ItemsSource = items;
        }

        // ================== 2. Тренировка ==================
        private void LoadWorkout()
        {
            var program = Core.kursEntities.TrainingPrograms
                .Where(p => p.ClientID == Core.user.UserId)
                .OrderByDescending(p => p.StartDate)
                .FirstOrDefault();

            if (program == null || program.StartDate.Date > DateTime.Today)
            {
                ShowNoWorkout();
                return;
            }

            var days = Core.kursEntities.ProgramDays
                .Include("ProgramExercises.Exercises")
                .Where(d => d.ProgramId == program.ProgramId)
                .OrderBy(d => d.DayNumber)
                .ToList();

            if (days.Count == 0)
            {
                ShowNoWorkout();
                return;
            }

            // Цикл: День 1 → День 2 → … → День N → День 1 → …
            int offset = (DateTime.Today - program.StartDate.Date).Days;
            int index = offset % days.Count;
            var todayDay = days[index];

            if (todayDay.ProgramExercises == null || todayDay.ProgramExercises.Count == 0)
            {
                ShowNoWorkout();
                return;
            }

            WorkoutGroup.Header = "Тренировка сегодня — " + todayDay.DisplayTitle;
            Exercises.ItemsSource = todayDay.SortedExercises;
            Exercises.Visibility = Visibility.Visible;
            WorkoutEmpty.Visibility = Visibility.Collapsed;
        }

        private void ShowNoWorkout()
        {
            WorkoutGroup.Header = "Тренировка сегодня";
            Exercises.ItemsSource = null;
            Exercises.Visibility = Visibility.Collapsed;
            WorkoutEmpty.Visibility = Visibility.Visible;
        }

        // ================== 3. БЖУ ==================
        private void LoadNutrition()
        {
            var target = Core.kursEntities.NutritionTargets
                .Where(t => t.UserID == Core.user.UserId
                         && t.ValidFrom <= DateTime.Today
                         && (!t.ValidTo.HasValue || DateTime.Today <= t.ValidTo.Value))
                .OrderByDescending(t => t.ValidFrom)
                .FirstOrDefault();

            var todayStart = DateTime.Today;
            var tomorrowStart = todayStart.AddDays(1);

            var meals = Core.kursEntities.Meal_Foods
                .Include("Foods")
                .Where(mf => mf.Meal.ClientID == Core.user.UserId
                          && mf.Meal.Date >= todayStart
                          && mf.Meal.Date < tomorrowStart)
                .ToList();

            double prot = 0, fat = 0, carbs = 0;
            foreach (var mf in meals)
            {
                if (mf.Foods == null) continue;
                double k = (mf.WeightInG ?? 0) / 100.0;
                prot += mf.Foods.ProteinG * k;
                fat += mf.Foods.FatG * k;
                carbs += mf.Foods.CarbsG * k;
            }
            double kcal = prot * 4 + fat * 9 + carbs * 4;

            int tProt = target?.ProteinTargetG ?? 0;
            int tFat = target?.FatTargetG ?? 0;
            int tCarbs = target?.CarbsTargetG ?? 0;
            int tKcal = target?.CalculatedCalories ?? 0;

            RunProtein.Text = $"{prot:0.#} / {tProt} г";
            RunFat.Text = $"{fat:0.#} / {tFat} г";
            RunCarbs.Text = $"{carbs:0.#} / {tCarbs} г";
            RunCalories.Text = $"{kcal:0} / {tKcal}";

            BorderProtein.BorderBrush = GetBrush(prot, tProt);
            BorderFat.BorderBrush = GetBrush(fat, tFat);
            BorderCarbs.BorderBrush = GetBrush(carbs, tCarbs);
            BorderCalories.BorderBrush = GetBrush(kcal, tKcal);

            TxtTargetHint.Text = target == null
                ? "Активная цель по питанию не задана."
                : $"Цель: {target.PeriodDisplay}. Зелёная рамка — норма достигнута, красная — нет.";
        }

        private static Brush GetBrush(double consumed, int target)
        {
            if (target <= 0) return Brushes.LightGray;
            return consumed >= target ? Brushes.SeaGreen : Brushes.IndianRed;
        }

        // ================== 4. Данные дня ==================
        private void LoadDayInfo()
        {
            var todayStart = DateTime.Today;
            var tomorrowStart = todayStart.AddDays(1);

            // Сон
            var sleep = Core.kursEntities.SleepLogs
                .Where(s => s.UserID == Core.user.UserId
                         && s.SleepDate >= todayStart && s.SleepDate < tomorrowStart)
                .FirstOrDefault();
            RunSleep.Text = sleep != null
                ? $"{sleep.QualityScore} / 10"
                : "нет записи";

            // Получено ккал
            double intake = Function.CalorIcintake(Core.user.UserId);
            RunIntake.Text = intake.ToString("0") + " ккал";

            // Потрачено
            if (Core.profile == null) Core.SelectProfile();
            double bmr = Function.BMR(Core.profile);
            double activity = Function.ActivityCalories(Core.user.UserId, DateTime.Today);
            double burned = bmr + activity;

            RunBurned.Text = burned.ToString("0") + " ккал";
            RunActivity.Text = $"Из активности: {activity:0} ккал  ·  BMR: {bmr:0} ккал";
        }

        // ================== Отчёт ==================
        private void Report_Click(object sender, RoutedEventArgs e)
        {
            if (Core.user == null) return;

            var sfd = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "Excel (*.xlsx)|*.xlsx",
                FileName = $"report_{Core.user.UserId}_{DateTime.Today:yyyyMMdd}.xlsx",
                Title = "Сохранить отчёт"
            };
            if (sfd.ShowDialog() != true) return;

            try
            {
                string path = ReportService.GenerateDailyReport(
                    Core.user.UserId, DateTime.Today, sfd.FileName);

                var r = MessageBox.Show(
                    "Отчёт сохранён:\n" + path + "\n\nОткрыть файл?",
                    "Готово", MessageBoxButton.YesNo, MessageBoxImage.Information);

                if (r == MessageBoxResult.Yes)
                    System.Diagnostics.Process.Start(path);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка формирования отчёта: " + ex.Message,
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
