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
    /// Логика взаимодействия для NutritionPlanPage.xaml
    /// </summary>
        public partial class NutritionPlanPage : Page
        {
            private NutritionTargets _currentTarget;  // null = создаём новую
            private bool _suppressEvents;             // защита от рекурсии

            public NutritionPlanPage()
            {
                InitializeComponent();
                Loaded += NutritionPlanPage_Loaded;
            }

            // ===== Инициализация =====
            private void NutritionPlanPage_Loaded(object sender, RoutedEventArgs e)
            {
                if (Core.user == null)
                {
                    MessageBox.Show("Пользователь не выбран.");
                    NavigationService?.GoBack();
                    return;
                }

                LoadActiveTarget();

                if (_currentTarget != null)
                    FillForm(_currentTarget);
                else
                    ResetForm(new NutritionTargets
                    {
                        ProteinTargetG = 100,
                        FatTargetG = 70,
                        CarbsTargetG = 250,
                        ValidFrom = DateTime.Today
                    });
            }

            private void LoadActiveTarget()
            {
                var today = DateTime.Today;

                _currentTarget = Core.kursEntities.NutritionTargets
                    .Where(t => t.UserID == Core.user.UserId
                             && t.ValidFrom <= today
                             && (!t.ValidTo.HasValue || today <= t.ValidTo.Value))
                    .OrderByDescending(t => t.ValidFrom)
                    .FirstOrDefault();

                if (_currentTarget != null)
                {
                    TxtCurrent.Text =
                        $"{_currentTarget.CalculatedCalories} ккал  ·  " +
                        $"Б {_currentTarget.ProteinTargetG} / " +
                        $"Ж {_currentTarget.FatTargetG} / " +
                        $"У {_currentTarget.CarbsTargetG} г   " +
                        $"({_currentTarget.PeriodDisplay})";
                    TxtCurrent.Foreground = System.Windows.Media.Brushes.Black;
                    BtnDelete.IsEnabled = true;
                }
                else
                {
                    TxtCurrent.Text =
                        "Активная цель не задана. Заполните и сохраните форму ниже.";
                    TxtCurrent.Foreground = System.Windows.Media.Brushes.DarkGray;
                    BtnDelete.IsEnabled = false;
                }
            }

            // ===== Заполнение / сброс формы =====
            private void FillForm(NutritionTargets t)
            {
                _suppressEvents = true;

                DpFrom.SelectedDate = t.ValidFrom;
                ChkNoEnd.IsChecked = !t.ValidTo.HasValue;
                DpTo.IsEnabled = t.ValidTo.HasValue;
                DpTo.SelectedDate = t.ValidTo;

                TxtProtein.Text = t.ProteinTargetG.ToString();
                TxtFat.Text = t.FatTargetG.ToString();
                TxtCarbs.Text = t.CarbsTargetG.ToString();

                _suppressEvents = false;

                UpdateKcal();
                TxtStatus.Text = "Редактирование существующей цели.";
                BtnDelete.IsEnabled = t.TargetId != 0;
            }

            private void ResetForm(NutritionTargets template)
            {
                _suppressEvents = true;

                DpFrom.SelectedDate = template.ValidFrom;
                ChkNoEnd.IsChecked = !template.ValidTo.HasValue;
                DpTo.IsEnabled = template.ValidTo.HasValue;
                DpTo.SelectedDate = template.ValidTo;

                TxtProtein.Text = template.ProteinTargetG.ToString();
                TxtFat.Text = template.FatTargetG.ToString();
                TxtCarbs.Text = template.CarbsTargetG.ToString();

                _suppressEvents = false;

                UpdateKcal();
                TxtStatus.Text = "Новая цель — заполните и сохраните.";
                BtnDelete.IsEnabled = false;
            }

            // ===== Расчёт калорий =====
            private void Macros_TextChanged(object sender, TextChangedEventArgs e)
            {
                if (_suppressEvents) return;
                UpdateKcal();
            }

            private void UpdateKcal()
            {
                if (TxtKcal == null) return;

                int p = ParseInt(TxtProtein.Text);
                int f = ParseInt(TxtFat.Text);
                int c = ParseInt(TxtCarbs.Text);
                int kcal = p * 4 + f * 9 + c * 4;

                TxtKcal.Text = kcal > 0 ? kcal + " ккал" : "—";
            }

            private static int ParseInt(string s)
            {
                int v;
                return int.TryParse((s ?? string.Empty).Trim(), out v) ? v : 0;
            }

            // ===== Только цифры =====
            private void NumberOnly_PreviewTextInput(object sender, TextCompositionEventArgs e)
            {
                foreach (char ch in e.Text)
                    if (!char.IsDigit(ch)) { e.Handled = true; return; }
            }

            // ===== «Бессрочно» =====
            private void ChkNoEnd_Changed(object sender, RoutedEventArgs e)
            {
                if (_suppressEvents) return;

                bool noEnd = ChkNoEnd.IsChecked == true;
                DpTo.IsEnabled = !noEnd;
                if (noEnd) DpTo.SelectedDate = null;
                else if (!DpTo.SelectedDate.HasValue)
                    DpTo.SelectedDate = DpFrom.SelectedDate?.AddMonths(1) ?? DateTime.Today.AddMonths(1);

                Period_Changed(null, null);
            }

            // ===== Проверка периода =====
            private void Period_Changed(object sender, SelectionChangedEventArgs e)
            {
                if (_suppressEvents) return;

                if (!DpFrom.SelectedDate.HasValue)
                {
                    TxtStatus.Text = "Укажите дату начала действия.";
                    return;
                }

                if (ChkNoEnd.IsChecked != true
                    && DpTo.SelectedDate.HasValue
                    && DpTo.SelectedDate.Value.Date < DpFrom.SelectedDate.Value.Date)
                {
                    TxtStatus.Text = "Внимание: дата окончания раньше даты начала.";
                    return;
                }

                TxtStatus.Text = string.Empty;
            }

            // ===== Сохранение =====
            private void Save_Click(object sender, RoutedEventArgs e)
            {
                if (!DpFrom.SelectedDate.HasValue)
                {
                    MessageBox.Show("Укажите дату начала действия.");
                    return;
                }

                var from = DpFrom.SelectedDate.Value.Date;
                DateTime? to = ChkNoEnd.IsChecked == true ? (DateTime?)null : DpTo.SelectedDate?.Date;

                if (to.HasValue && to.Value < from)
                {
                    MessageBox.Show("Дата окончания не может быть раньше даты начала.");
                    return;
                }

                int prot = ParseInt(TxtProtein.Text);
                int fat = ParseInt(TxtFat.Text);
                int carbs = ParseInt(TxtCarbs.Text);

                if (prot <= 0 || fat <= 0 || carbs <= 0)
                {
                    MessageBox.Show("Все поля БЖУ должны быть положительными числами.");
                    return;
                }
            int currentUserId = Core.user.UserId;
            int excludeTargetId = _currentTarget != null ? _currentTarget.TargetId : 0;
            DateTime fromDate = from;
            var overlapping = Core.kursEntities.NutritionTargets
                .Where(t => t.UserID == currentUserId
                         && t.TargetId != excludeTargetId
                         && (!to.HasValue || t.ValidFrom <= to.Value)
                         && (!t.ValidTo.HasValue || t.ValidTo.Value >= fromDate))
                .ToList();

            if (overlapping.Count > 0)
                {
                    var msg = "Период пересекается с существующими целями:\n" +
                              string.Join("\n", overlapping.Select(o =>
                                  "  " + o.PeriodDisplay));
                    msg += "\n\nВсё равно сохранить?";
                    if (MessageBox.Show(msg, "Пересечение периодов",
                            MessageBoxButton.YesNo, MessageBoxImage.Warning)
                        != MessageBoxResult.Yes) return;
                }

                try
                {
                    if (_currentTarget == null || _currentTarget.TargetId == 0)
                    {
                        _currentTarget = new NutritionTargets
                        {
                            UserID = Core.user.UserId
                        };
                        Core.kursEntities.NutritionTargets.Add(_currentTarget);
                    }

                    _currentTarget.ValidFrom = from;
                    _currentTarget.ValidTo = to;
                    _currentTarget.ProteinTargetG = prot;
                    _currentTarget.FatTargetG = fat;
                    _currentTarget.CarbsTargetG = carbs;

                    Core.kursEntities.SaveChanges();

                    TxtStatus.Text = "Сохранено.";
                    BtnDelete.IsEnabled = true;

                    LoadActiveTarget();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Ошибка сохранения: " + ex.Message);
                }
            }

            // ===== Удаление =====
            private void Delete_Click(object sender, RoutedEventArgs e)
            {
                if (_currentTarget == null || _currentTarget.TargetId == 0)
                {
                    MessageBox.Show("Цель не сохранена.");
                    return;
                }

                var r = MessageBox.Show(
                    "Удалить цель за период " + _currentTarget.PeriodDisplay + "?",
                    "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                if (r != MessageBoxResult.Yes) return;

                try
                {
                    Core.kursEntities.NutritionTargets.Remove(_currentTarget);
                    Core.kursEntities.SaveChanges();

                    _currentTarget = null;
                    ResetForm(new NutritionTargets
                    {
                        ProteinTargetG = 100,
                        FatTargetG = 70,
                        CarbsTargetG = 250,
                        ValidFrom = DateTime.Today
                    });
                    TxtStatus.Text = "Цель удалена.";

                    LoadActiveTarget();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Ошибка удаления: " + ex.Message);
                }
            }
            private void Back_Click(object sender, RoutedEventArgs e)
            {
                NavigationService?.GoBack();
            }
        }
    }
