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
    /// Логика взаимодействия для TrainingProgramViewPage.xaml
    /// </summary>
    public partial class TrainingProgramViewPage : Page
    {
        public TrainingProgramViewPage()
        {
            InitializeComponent();
            Loaded += TrainingProgramViewPage_Loaded;
        }

        private void TrainingProgramViewPage_Loaded(object sender, RoutedEventArgs e)
        {
            var prevId = (CmbPrograms.SelectedItem as TrainingPrograms)?.ProgramId;
            LoadPrograms(prevId);
        }

        private void LoadPrograms(int? keepSelectedId)
        {
            if (Core.user == null)
            {
                CmbPrograms.ItemsSource = null;
                IcDays.ItemsSource = null;
                return;
            }

            var programs = Core.kursEntities.TrainingPrograms
                .Where(p => p.ClientID == Core.user.UserId
                         || p.TrainerID == Core.user.UserId)
                .OrderByDescending(p => p.StartDate)
                .ToList();

            CmbPrograms.ItemsSource = programs;

            if (programs.Count == 0)
            {
                IcDays.ItemsSource = null;
                return;
            }

            var target = keepSelectedId.HasValue
                ? programs.FirstOrDefault(p => p.ProgramId == keepSelectedId.Value)
                : programs.First();

            CmbPrograms.SelectedItem = target ?? programs.First();
        }

        private void CmbPrograms_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!(CmbPrograms.SelectedItem is TrainingPrograms program))
            {
                IcDays.ItemsSource = null;
                return;
            }
            var days = Core.kursEntities.ProgramDays
                .Include("ProgramExercises.Exercises")
                .Where(d => d.ProgramId == program.ProgramId)
                .OrderBy(d => d.DayNumber)
                .ToList();

            IcDays.ItemsSource = days;
        }

        private void EditDay_Click(object sender, RoutedEventArgs e)
        {
            if (!(sender is Button btn) || !(btn.Tag is int dayId)) return;
            NavigationService?.Navigate(new ProgramDayEditPage(dayId));
        }
    }
}

