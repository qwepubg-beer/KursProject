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
using System.Windows.Threading;
using WpfApp1.Functions;
using WpfApp1.Pages;
using WpfApp1.res;
using WpfApp1.Services;
using static WpfApp1.Function;
namespace WpfApp1
{
    /// <summary>
    /// Логика взаимодействия для MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private DispatcherTimer _closeTimer;
        public MainWindow()
        {
            InitializeComponent();
            MainFrame.NavigationService.Navigate(new AuthPage());
            MainFrame.Navigating += MainFrame_Navigating;
        }
        private void MainFrame_Navigating(object sender, NavigatingCancelEventArgs e)
        {
            if (MainFrame.Content is ITrackChanges currentPage)
            {
                if (currentPage.HasUnsavedChanges())
                {
                    var result = MessageBox.Show("У вас есть несохраненные изменения! Вы уверены, что хотите покинуть страницу? Все несохраненные данные будут потеряны.", "Предупреждение", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                    if (result == MessageBoxResult.No)
                    {
                        e.Cancel = true;
                    }
                }
            }
        }
        private void Back_Click(object sender, RoutedEventArgs e)
        {
            if(MainFrame.NavigationService.CanGoBack)
            {
                MainFrame.NavigationService.GoBack();
            }
        }
        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show("Закрыть приложение?","Подтверждение",MessageBoxButton.YesNo,MessageBoxImage.Question);
            if (result == MessageBoxResult.Yes)
                this.Close();
        }
        public void LoadDate()
        {
            if (IsEnter() && Core.user.IsActive) 
            {
                var themeService = new ThemeService();
                string savedTheme = SettingsRepository.GetTheme(Core.user.UserId);
                themeService.Apply(savedTheme);
                switch (Core.user.RoleId)
                { 
                    case 1: User_menu.Visibility = Visibility.Visible;
                        MainFrame.NavigationService.Navigate(new LogMealPage());
                        break;
                    case 2: 
                        break;
                    case 3:
                        Admin_menu.Visibility = Visibility.Visible;
                        MainFrame.NavigationService.Navigate(new AdminListUser());
                        break;
                }
            }
        }
        private void Account_Click(object sender, RoutedEventArgs e)
        {
            MainFrame.NavigationService.Navigate(new ProfilePage());
        }

        private void Users_Click(object sender, RoutedEventArgs e)
        {
            MainFrame.NavigationService.Navigate(new AdminListUser());
        }

        private void Diagrams_Click(object sender, RoutedEventArgs e)
        {
            MainFrame.NavigationService.Navigate(new DiagramPage());
        }

        private void Measurement_Click(object sender, RoutedEventArgs e)
        {
            MainFrame.NavigationService.Navigate(new Measurement());
        }
        private void Records_MouseEnter(object sender, MouseEventArgs e)
        {
            CancelClose();
            RecordsPopup.IsOpen = true;
        }

        private void Records_MouseLeave(object sender, MouseEventArgs e)
        {
            StartClose();
        }
        private void PopupContent_MouseEnter(object sender, MouseEventArgs e)
        {
            CancelClose();
        }

        private void PopupContent_MouseLeave(object sender, MouseEventArgs e)
        {
            StartClose();
        }

        private void StartClose()
        {
            CancelClose();
            _closeTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
            _closeTimer.Tick += (s, e) =>
            {
                CancelClose();
                RecordsPopup.IsOpen = false;
            };
            _closeTimer.Start();
        }

        private void CancelClose()
        {
            if (_closeTimer != null)
            {
                _closeTimer.Stop();
                _closeTimer = null;
            }
        }
        private void Meal_Click(object sender, RoutedEventArgs e)
        {
            RecordsPopup.IsOpen = false;
            MainFrame.NavigationService.Navigate(new LogMealPage());
        }

        private void Activity_Click(object sender, RoutedEventArgs e)
        {
            RecordsPopup.IsOpen = false;
            MainFrame.NavigationService.Navigate(new LogActive());
        }

        private void Meas_Click(object sender, RoutedEventArgs e)
        {
            RecordsPopup.IsOpen = false;
            MainFrame.NavigationService.Navigate(new Measurement());
        }

        private void Diagr_Click(object sender, RoutedEventArgs e)
        {
            RecordsPopup.IsOpen = false;
            MainFrame.NavigationService.Navigate(new DiagramPage());
        }
        private void Logout_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show("Выйти из аккаунта?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result == MessageBoxResult.Yes)
            {
                if (Core.user != null)
                {
                    switch (Core.user.RoleId)
                    {
                        case 1:
                            User_menu.Visibility = Visibility.Collapsed;
                            break;
                        case 2:
                            break;
                        case 3:
                            Admin_menu.Visibility = Visibility.Collapsed;
                            break;
                    }
                    Core.Clear();
                    MainFrame.Navigated += MainFrame_Navigated_ClearHistory;
                    MainFrame.NavigationService.Navigate(new AuthPage());
                }
            }
        }
        private void MainFrame_Navigated_ClearHistory(object sender, NavigationEventArgs e)
        {
            MainFrame.Navigated -= MainFrame_Navigated_ClearHistory;
            while (MainFrame.NavigationService.CanGoBack)
            {
                MainFrame.NavigationService.RemoveBackEntry();
            }
        }
        private void Products_Click(object sender, RoutedEventArgs e)
        {
            MainFrame.NavigationService.Navigate(new AdminProductPage());
        }

        private void ChangePas_Click(object sender, RoutedEventArgs e)
        {
            MainFrame.NavigationService.Navigate(new ChangePassPage());
        }

        private void SleepButton_Click(object sender, RoutedEventArgs e)
        {
            RecordsPopup.IsOpen = false;
            MainFrame.NavigationService.Navigate(new SleepLogPage());
        }

        private void Traning_Click(object sender, RoutedEventArgs e)
        {
            MainFrame.NavigationService.Navigate(new TrainingProgramViewPage());
        }

        private void MainPage_Click(object sender, RoutedEventArgs e)
        {
            MainFrame.NavigationService.Navigate(new MainPage());
        }

        private void Plan_Click(object sender, RoutedEventArgs e)
        {
            MainFrame.NavigationService.Navigate(new NutritionPlanPage());
        }

        private void Exercizes_Click(object sender, RoutedEventArgs e)
        {
            MainFrame.NavigationService.Navigate(new AdminExercisesPage());
        }
    }
}
