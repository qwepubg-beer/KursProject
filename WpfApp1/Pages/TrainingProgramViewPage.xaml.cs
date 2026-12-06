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
using WpfApp1.windows;

namespace WpfApp1.Pages
{
    /// <summary>
    /// Логика взаимодействия для TrainingProgramViewPage.xaml
    /// </summary>
    public partial class TrainingProgramViewPage : Page
    {
        private TrainingPrograms _program;

        public TrainingProgramViewPage()
        {
            InitializeComponent();
            Loaded += TrainingProgramViewPage_Loaded;
        }

        private void TrainingProgramViewPage_Loaded(object sender, RoutedEventArgs e)
        {
            if (Core.user == null)
            {
                MessageBox.Show("Пользователь не выбран.");
                return;
            }
            LoadProgram();
        }

        private void LoadProgram()
        {
            _program = Core.kursEntities.TrainingPrograms
                .Where(p => p.ClientID == Core.user.UserId)
                .OrderByDescending(p => p.StartDate)
                .FirstOrDefault();

            if (_program == null)
            {
                var result = MessageBox.Show(
                    "У вас ещё нет тренировочной программы. Создать её сейчас?",
                    "Тренировочная программа",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    // Открываем универсальное окно в режиме создания
                    OpenEditWindow(null);
                }
                else
                {
                    ShowEmptyState();
                }
            }
            else
            {
                ShowProgram();
            }
        }

        // ===== Состояние «программы нет» =====
        private void ShowEmptyState()
        {
            TxtProgramTitle.Text = "Программа не задана";
            TxtProgramInfo.Text = "Нажмите «Создать программу», чтобы задать название, цель и даты.";
            BtnEditProgram.Content = "Создать программу";
            IcDays.ItemsSource = null;
        }

        // ===== Состояние «программа есть» =====
        private void ShowProgram()
        {
            TxtProgramTitle.Text = string.IsNullOrWhiteSpace(_program.Title)
                ? "Тренировочная программа"
                : _program.Title;

            // Цель берём отдельным запросом — чтобы не зависеть от
            // состояния навигации Goals в трекинг-контексте
            var goal = Core.kursEntities.Goals
                .FirstOrDefault(g => g.GoalId == _program.GoalId);
            var goalName = goal != null ? goal.Name : "—";   // ← при необходимости замените .Name

            var endDate = _program.EndDate.HasValue
                ? _program.EndDate.Value.ToString("dd.MM.yyyy")
                : "бессрочно";

            TxtProgramInfo.Text =
                $"Цель: {goalName}   ·   {_program.StartDate:dd.MM.yyyy} — {endDate}";

            BtnEditProgram.Content = "Редактировать программу";

            var days = Core.kursEntities.ProgramDays
                .Include("ProgramExercises.Exercises")
                .Where(d => d.ProgramId == _program.ProgramId)
                .OrderBy(d => d.DayNumber)
                .ToList();

            IcDays.ItemsSource = days;
        }

        // ===== Кнопка «Редактировать / Создать» =====
        private void EditProgram_Click(object sender, RoutedEventArgs e)
        {
            OpenEditWindow(_program);
        }

        // ===== Универсальный вызов окна =====
        private void OpenEditWindow(TrainingPrograms program)
        {
            var win = new ProgramEditWindow(program)
            {
                Owner = Window.GetWindow(this)
            };

            if (win.ShowDialog() == true)
            {
                // Перезагружаем страницу, чтобы подтянуть новую/изменённую программу
                LoadProgram();
            }
        }

        // ===== Редактирование дня =====
        private void EditDay_Click(object sender, RoutedEventArgs e)
        {
            if (!(sender is Button btn) || !(btn.Tag is int dayId)) return;
            NavigationService?.Navigate(new ProgramDayEditPage(dayId));
        }
    }
}

