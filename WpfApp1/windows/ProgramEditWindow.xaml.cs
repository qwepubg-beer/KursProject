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
using System.Windows.Shapes;
using WpfApp1.res;

namespace WpfApp1.windows
{
    /// <summary>
    /// Логика взаимодействия для ProgramEditWindow.xaml
    /// </summary>
    public partial class ProgramEditWindow : Window
    {
        private readonly TrainingPrograms _program;
        private readonly bool _isNew;

        /// <param name="program">Существующая программа или null для создания новой.</param>
        public ProgramEditWindow(TrainingPrograms program)
        {
            InitializeComponent();

            _isNew = program == null;
            _program = program;

            LoadGoals();

            if (_isNew)
            {
                Title = "Новая тренировочная программа";
                DpStart.SelectedDate = DateTime.Today;
                ChkNoEnd.IsChecked = true;
                DpEnd.IsEnabled = false;
            }
            else
            {
                Title = "Редактирование тренировочной программы";
                TxtTitle.Text = program.Title ?? string.Empty;
                CmbGoal.SelectedValue = program.GoalId;
                DpStart.SelectedDate = program.StartDate;

                ChkNoEnd.IsChecked = !program.EndDate.HasValue;
                DpEnd.IsEnabled = program.EndDate.HasValue;
                DpEnd.SelectedDate = program.EndDate;

                TxtNotes.Text = program.Notes ?? string.Empty;
            }
        }

        private void LoadGoals()
        {
            // Если у Goals другое поле названия — поменяйте DisplayMemberPath выше
            var goals = Core.kursEntities.Goals
                .OrderBy(g => g.Name)
                .ToList();
            CmbGoal.ItemsSource = goals;
        }

        private void ChkNoEnd_Changed(object sender, RoutedEventArgs e)
        {
            bool noEnd = ChkNoEnd.IsChecked == true;
            DpEnd.IsEnabled = !noEnd;
            if (noEnd) DpEnd.SelectedDate = null;
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            TxtError.Text = string.Empty;

            if (string.IsNullOrWhiteSpace(TxtTitle.Text))
            {
                TxtError.Text = "Укажите название программы.";
                return;
            }

            if (CmbGoal.SelectedValue == null)
            {
                TxtError.Text = "Выберите цель.";
                return;
            }

            if (!DpStart.SelectedDate.HasValue)
            {
                TxtError.Text = "Укажите дату начала.";
                return;
            }

            var start = DpStart.SelectedDate.Value.Date;
            DateTime? end = ChkNoEnd.IsChecked == true
                ? (DateTime?)null
                : DpEnd.SelectedDate?.Date;

            if (end.HasValue && end.Value < start)
            {
                TxtError.Text = "Дата окончания не может быть раньше даты начала.";
                return;
            }

            try
            {
                TrainingPrograms target = _program;

                if (_isNew)
                {
                    target = new TrainingPrograms
                    {
                        ClientID = Core.user.UserId
                    };
                    Core.kursEntities.TrainingPrograms.Add(target);
                }

                target.Title = TxtTitle.Text.Trim();
                target.GoalId = (int)CmbGoal.SelectedValue;
                target.StartDate = start;
                target.EndDate = end;
                target.Notes = string.IsNullOrWhiteSpace(TxtNotes.Text)
                    ? null
                    : TxtNotes.Text.Trim();
                target.UpdatedAt = DateTime.Now;

                Core.kursEntities.SaveChanges();

                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                TxtError.Text = "Ошибка сохранения: " + ex.Message;
            }
        }
    }
}
