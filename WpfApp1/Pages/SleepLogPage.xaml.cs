using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Navigation;
using WpfApp1.Functions;
using WpfApp1.res;
using static WpfApp1.Services.MessedgeHelper;
namespace WpfApp1.Pages
{
    public partial class SleepLogPage : Page, ITrackChanges
    {
        private SleepLogs _currentLog;

        public SleepLogPage()
        {
            InitializeComponent();
            Loaded += SleepLogPage_Loaded;
        }

        private void SleepLogPage_Loaded(object sender, RoutedEventArgs e)
        {
            if (Core.user == null)
            {
                MessageBox.Show("Пользователь не выбран.");
                NavigationService?.GoBack();
                return;
            }

            DpSleepDate.SelectedDate = DateTime.Today;
            LoadLogForDate(DateTime.Today);
            RefreshHistory();
        }

        private void DpSleepDate_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DpSleepDate.SelectedDate.HasValue)
                LoadLogForDate(DpSleepDate.SelectedDate.Value);
        }

        private void LoadLogForDate(DateTime date)
        {
            var dayStart = date.Date;
            var dayEnd = dayStart.AddDays(1);

            _currentLog = Core.kursEntities.SleepLogs
                .FirstOrDefault(l => l.UserID == Core.user.UserId
                                  && l.SleepDate >= dayStart
                                  && l.SleepDate < dayEnd);

            if (_currentLog != null)
            {
                SldQuality.Value = _currentLog.QualityScore;
                TxtNotes.Text = _currentLog.Notes ?? string.Empty;
                BtnDelete.IsEnabled = true;
                TxtStatus.Text = "Запись за эту дату существует — режим редактирования.";
            }
            else
            {
                SldQuality.Value = 5;
                TxtNotes.Text = string.Empty;
                BtnDelete.IsEnabled = false;
                TxtStatus.Text = "Новая запись.";
            }

            UpdateQualityHint();
        }

        private void SldQuality_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (TxtQualityHint != null) UpdateQualityHint();
        }

        private void UpdateQualityHint()
        {
            var v = Math.Round((float)SldQuality.Value, 1);
            TxtQualityHint.Text = $"{v} часов";
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (!DpSleepDate.SelectedDate.HasValue)
            {
                MessageBox.Show("Укажите дату.");
                return;
            }

            var date = DpSleepDate.SelectedDate.Value.Date;

            if (date > DateTime.Today)
            {
                var r = MessageBox.Show("Дата в будущем. Всё равно сохранить?", "Проверка",
                    MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (r != MessageBoxResult.Yes) return;
            }

            try
            {
                if (_currentLog == null)
                {
                    _currentLog = new SleepLogs
                    {
                        UserID = Core.user.UserId,
                        SleepDate = date
                    };
                    Core.kursEntities.SleepLogs.Add(_currentLog);
                }
                _currentLog.SleepDate = date;
                _currentLog.QualityScore = (byte)SldQuality.Value;
                _currentLog.Notes = string.IsNullOrWhiteSpace(TxtNotes.Text) ? null : TxtNotes.Text.Trim();

                Core.kursEntities.SaveChanges();
                BtnDelete.IsEnabled = true;
                TxtStatus.Text = "Сохранено.";
                RefreshHistory();
            }
            catch (Exception ex)
            {
                ShowError("Ошибка сохранения: " + ex.Message);
            }
        }

        private void Delete_Click(object sender, RoutedEventArgs e)
        {
            if (_currentLog == null || _currentLog.SleepLogId == 0)
            {
                ShowWarning("Запись ещё не сохранена.");
                return;
            }

            var r = MessageBox.Show("Удалить запись за " + _currentLog.SleepDate.ToString("dd.MM.yyyy") + "?",
                "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (r != MessageBoxResult.Yes) return;

            try
            {
                Core.kursEntities.SleepLogs.Remove(_currentLog);
                Core.kursEntities.SaveChanges();

                _currentLog = null;
                SldQuality.Value = 5;
                TxtNotes.Text = string.Empty;
                BtnDelete.IsEnabled = false;
                TxtStatus.Text = "Запись удалена.";
                RefreshHistory();
            }
            catch (Exception ex)
            {
                ShowError("Ошибка удаления: " + ex.Message);
            }
        }

        private void RefreshHistory()
        {
            var items = Core.kursEntities.SleepLogs
                .Where(l => l.UserID == Core.user.UserId)
                .OrderByDescending(l => l.SleepDate)
                .Take(60)
                .ToList();

            DgHistory.ItemsSource = items;
        }

        private void History_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DgHistory.SelectedItem is SleepLogs log)
            {
                DpSleepDate.SelectedDate = log.SleepDate.Date;
            }
        }

        private void Back_Click(object sender, RoutedEventArgs e)
        {
            NavigationService?.GoBack();
        }

        // ================= ITrackChanges =================
        public bool HasUnsavedChanges()
        {
            if (!DpSleepDate.SelectedDate.HasValue) return false;

            var date = DpSleepDate.SelectedDate.Value.Date;
            var quality = (byte)SldQuality.Value;
            var notes = string.IsNullOrWhiteSpace(TxtNotes.Text) ? null : TxtNotes.Text.Trim();

            if (_currentLog == null)
            {
                // Если записи нет (создаем новую), проверяем, менял ли пользователь значения по умолчанию
                return quality != 5 || notes != null;
            }

            // Сравниваем текущие значения UI со значениями в БД
            return _currentLog.SleepDate.Date != date ||
                   _currentLog.QualityScore != quality ||
                   (_currentLog.Notes ?? string.Empty).Trim() != (notes ?? string.Empty);
        }
    }
}