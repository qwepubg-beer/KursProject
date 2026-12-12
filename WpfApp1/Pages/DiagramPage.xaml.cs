using ClosedXML.Excel;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Forms.DataVisualization.Charting;
using WpfApp1.res;
using static WpfApp1.Function;
using static WpfApp1.Services.MessedgeHelper;

namespace WpfApp1.Pages
{
    public partial class DiagramPage : Page
    {
        public DiagramPage()
        {
            InitializeComponent();
            TypeDiagram.SelectionChanged += TypeDiagram_SelectionChanged;
            Loaded += DiagramPage_Loaded;
        }
        private void DiagramPage_Loaded(object sender, RoutedEventArgs e)
        {
            if (TypeDiagram.SelectedIndex < 0)
                TypeDiagram.SelectedIndex = 0;
            DpEnd.SelectedDate = DateTime.Today;
            DpStart.SelectedDate = DateTime.Today.AddDays(-6);
            UpdateDiagram();
        }
        private void TypeDiagram_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (IsLoaded) UpdateDiagram();
        }
        private void BtnUpdate_Click(object sender, RoutedEventArgs e)
        {
            UpdateDiagram();
        }
        void Diagramm2()
        {
            ChartEnergyBalance.ChartAreas.Clear();
            ChartEnergyBalance.Series.Clear();

            var area = new ChartArea("WeightArea");
            area.AxisX.Title = "Дата";
            area.AxisY.Title = "Вес (кг)";
            area.AxisX.MajorGrid.Enabled = false;
            area.AxisY.MajorGrid.LineColor = System.Drawing.Color.Gainsboro;
            area.AxisY.IsStartedFromZero = false;
            ChartEnergyBalance.ChartAreas.Add(area);

            var weightSeries = new Series("Вес")
            {
                ChartType = SeriesChartType.Spline,
                MarkerStyle = MarkerStyle.Circle,
                MarkerSize = 8,
                Color = System.Drawing.Color.DodgerBlue,
                IsValueShownAsLabel = true,
                LabelFormat = "0.0"
            };
            ChartEnergyBalance.Series.Add(weightSeries);
            LoadWeightData();
        }

        private void LoadWeightData()
        {
            var series = ChartEnergyBalance.Series["Вес"];
            series.Points.Clear();

            DateTime start = DpStart.SelectedDate.Value.Date;
            DateTime end = DpEnd.SelectedDate.Value.Date.AddDays(1);
            var data = Core.kursEntities.ProgressMeasurements
                .Where(p => p.UserID == Core.user.UserId && p.MeasuredAt >= start && p.MeasuredAt < end)
                .OrderBy(p => p.MeasuredAt)
                .ToList();

            if (data.Count == 0)
            {
                ShowWarning("Нет данных о весе за выбранный период.");
                return;
            }

            foreach (var item in data)
            {
                series.Points.AddXY(item.MeasuredAt.ToString("dd.MM"), item.WeightKg);
            }
        }
        private void UpdateDiagram()
        {
            if (TypeDiagram.SelectedIndex < 0 || !DpStart.SelectedDate.HasValue || !DpEnd.SelectedDate.HasValue)
                return;

            if (DpStart.SelectedDate.Value > DpEnd.SelectedDate.Value)
            {
                ShowWarning("Дата начала не может быть больше даты окончания.");
                return;
            }

            switch (TypeDiagram.SelectedIndex)
            {
                case 0: Diagramm1(); break; // Энергобаланс
                case 1: Diagramm2(); break; // Вес
                case 2: Diagramm3(); break; // Сон
            }
        }

        // В методе excelButton_Click обновите switch:
        private void excelButton_Click(object sender, RoutedEventArgs e)
        {
            switch (TypeDiagram.SelectedIndex)
            {
                case 0: Diagram1Excel(); break;
                case 1: Diagram2Excel(); break;
                case 2: Diagram3Excel(); break;
            }
        }

        void Diagramm1()
        {
            ChartEnergyBalance.ChartAreas.Clear();
            ChartEnergyBalance.Series.Clear();

            var area = new ChartArea("MainArea");
            area.AxisX.Title = "Дата";
            area.AxisY.Title = "Калории (ккал)";
            area.AxisY.IsStartedFromZero = true;
            area.AxisX.MajorGrid.Enabled = false;
            area.AxisY.MajorGrid.LineColor = System.Drawing.Color.Gainsboro;
            ChartEnergyBalance.ChartAreas.Add(area);

            var intakeSeries = new Series("Приход")
            {
                ChartType = SeriesChartType.Column,
                IsValueShownAsLabel = true,
                Color = System.Drawing.Color.MediumSeaGreen,
                LabelFormat = "0"
            };

            var expenditureSeries = new Series("Расход")
            {
                ChartType = SeriesChartType.Column,
                IsValueShownAsLabel = true,
                Color = System.Drawing.Color.Crimson,
                LabelFormat = "0"
            };

            ChartEnergyBalance.Series.Add(intakeSeries);
            ChartEnergyBalance.Series.Add(expenditureSeries);

            LoadEnergyData();
        }
        void Diagramm3()
        {
            ChartEnergyBalance.ChartAreas.Clear();
            ChartEnergyBalance.Series.Clear();

            var area = new ChartArea("SleepArea");
            area.AxisX.Title = "Дата";
            area.AxisY.Title = "Качество (0-10)";
            area.AxisY.Minimum = 0;
            area.AxisY.Maximum = 10;
            area.AxisX.MajorGrid.Enabled = false;
            area.AxisY.MajorGrid.LineColor = System.Drawing.Color.Gainsboro;
            ChartEnergyBalance.ChartAreas.Add(area);

            var sleepSeries = new Series("Сон")
            {
                ChartType = SeriesChartType.Column,
                IsValueShownAsLabel = true,
                Color = System.Drawing.Color.MediumPurple,
                LabelFormat = "0"
            };

            ChartEnergyBalance.Series.Add(sleepSeries);
            LoadSleepData();
        }
        private void LoadSleepData()
        {
            var series = ChartEnergyBalance.Series["Сон"];
            series.Points.Clear();

            DateTime start = DpStart.SelectedDate.Value.Date;
            DateTime end = DpEnd.SelectedDate.Value.Date.AddDays(1);

            var data = Core.kursEntities.SleepLogs
                .Where(s => s.UserID == Core.user.UserId && s.SleepDate >= start && s.SleepDate < end)
                .OrderBy(s => s.SleepDate)
                .ToList();

            if (data.Count == 0)
            {
                ShowWarning("Нет записей о сне за выбранный период.");
                return;
            }

            foreach (var item in data)
            {
                int pointIndex = series.Points.AddXY(item.SleepDate.ToString("dd.MM"), item.QualityScore);

                // Красим столбики: плохой сон (<=4) - красный, средний (5-7) - желтый, хороший (8-10) - зеленый
                if (item.QualityScore <= 4)
                    series.Points[pointIndex].Color = System.Drawing.Color.Crimson;
                else if (item.QualityScore <= 7)
                    series.Points[pointIndex].Color = System.Drawing.Color.Goldenrod;
                else
                    series.Points[pointIndex].Color = System.Drawing.Color.MediumSeaGreen;
            }
        }
        private void LoadEnergyData()
        {
            if (ChartEnergyBalance.Series.Count < 2) return;

            var intakeSeries = ChartEnergyBalance.Series["Приход"];
            var expenditureSeries = ChartEnergyBalance.Series["Расход"];

            intakeSeries.Points.Clear();
            expenditureSeries.Points.Clear();

            var data = GetDataForPeriod();
            if (data.Count == 0) return;

            foreach (var item in data)
            {
                string dayLabel = item.Date.ToString("dd.MM");
                intakeSeries.Points.AddXY(dayLabel, Math.Round(item.Intake, 0));
                expenditureSeries.Points.AddXY(dayLabel, Math.Round(item.Expenditure, 0));
            }
        }

        // ================= Логика получения данных =================

        private double GetActivityCalories(int userId, UserProfiles profile, DateTime dayStart)
        {
            if (profile?.WeightKg == null) return 0;

            DateTime dayEnd = dayStart.AddDays(1);
            var userActivities = Core.kursEntities.UsersActivity
                .Where(ua => ua.UserID == userId && ua.Date >= dayStart && ua.Date < dayEnd)
                .ToList();

            double total = 0;
            foreach (var ua in userActivities)
            {
                if (ua.Activity != null)
                {
                    double hours = ua.TimeMin / 60.0;
                    total += ua.Activity.MET * profile.WeightKg.Value * hours;
                }
            }
            return total;
        }

        private List<(DateTime Date, double Intake, double Expenditure)> GetDataForPeriod()
        {
            var result = new List<(DateTime, double, double)>();
            var profile = Core.kursEntities.UserProfiles.FirstOrDefault(p => p.UserID == Core.user.UserId);

            if (profile == null) return result;

            double bmr = BMR(profile);
            DateTime start = DpStart.SelectedDate.Value.Date;
            DateTime end = DpEnd.SelectedDate.Value.Date;

            for (DateTime day = start; day <= end; day = day.AddDays(1))
            {
                double intake = CalorIcintake(Core.user.UserId, day);
                double activity = GetActivityCalories(Core.user.UserId, profile, day);
                double expenditure = bmr + activity;

                result.Add((day, intake, expenditure));
            }

            return result;
        }
        void Diagram1Excel()
        {
            var data = GetDataForPeriod();

            if (data.Count == 0)
            {
                ShowWarning("Нет данных для выгрузки.");
                return;
            }

            var sfd = new SaveFileDialog
            {
                Filter = "Документ Excel (*.xlsx)|*.xlsx",
                FileName = $"Отчет_Энергобаланс_{DpStart.SelectedDate:yyyy-MM-dd}_{DpEnd.SelectedDate:yyyy-MM-dd}"
            };

            if (sfd.ShowDialog() != true) return;

            try
            {
                using (var workbook = new XLWorkbook())
                {
                    var worksheet = workbook.Worksheets.Add("Энергобаланс");

                    // Заголовки
                    worksheet.Cell(1, 1).Value = "Дата";
                    worksheet.Cell(1, 2).Value = "Приход (ккал)";
                    worksheet.Cell(1, 3).Value = "Расход (ккал)";
                    worksheet.Cell(1, 4).Value = "Баланс (ккал)";

                    // Стилизация заголовков
                    var headerRange = worksheet.Range("A1:D1");
                    headerRange.Style.Font.Bold = true;
                    headerRange.Style.Fill.BackgroundColor = XLColor.LightGray;
                    headerRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;

                    int row = 2;
                    foreach (var item in data)
                    {
                        double balance = item.Intake - item.Expenditure;

                        worksheet.Cell(row, 1).Value = item.Date.ToString("dd.MM.yyyy");
                        worksheet.Cell(row, 2).Value = Math.Round(item.Intake, 0);
                        worksheet.Cell(row, 3).Value = Math.Round(item.Expenditure, 0);
                        worksheet.Cell(row, 4).Value = Math.Round(balance, 0);

                        // Красим отрицательный баланс в красный
                        if (balance < 0)
                        {
                            worksheet.Cell(row, 4).Style.Font.FontColor = XLColor.Red;
                        }

                        row++;
                    }

                    // Автоширина колонок и границы
                    worksheet.Columns().AdjustToContents();
                    worksheet.RangeUsed().Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                    worksheet.RangeUsed().Style.Border.InsideBorder = XLBorderStyleValues.Thin;

                    workbook.SaveAs(sfd.FileName);
                }

                MessageBox.Show("Отчет успешно сохранен!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при экспорте в Excel: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        void Diagram2Excel()
        {
            DateTime start = DpStart.SelectedDate.Value.Date;
            DateTime end = DpEnd.SelectedDate.Value.Date.AddDays(1);

            var data = Core.kursEntities.ProgressMeasurements
                .Where(p => p.UserID == Core.user.UserId && p.MeasuredAt >= start && p.MeasuredAt < end)
                .OrderBy(p => p.MeasuredAt)
                .ToList();

            if (data.Count == 0)
            {
                ShowWarning("Нет данных для выгрузки.");
                return;
            }

            var sfd = new SaveFileDialog
            {
                Filter = "Документ Excel (*.xlsx)|*.xlsx",
                FileName = $"Отчет_Вес_{start:yyyy-MM-dd}_{end:yyyy-MM-dd}"
            };

            if (sfd.ShowDialog() != true) return;

            try
            {
                using (var workbook = new XLWorkbook())
                {
                    var worksheet = workbook.Worksheets.Add("Динамика веса");

                    worksheet.Cell(1, 1).Value = "Дата";
                    worksheet.Cell(1, 2).Value = "Вес (кг)";

                    var headerRange = worksheet.Range("A1:B1");
                    headerRange.Style.Font.Bold = true;
                    headerRange.Style.Fill.BackgroundColor = XLColor.LightGray;

                    int row = 2;
                    foreach (var item in data)
                    {
                        worksheet.Cell(row, 1).Value = item.MeasuredAt.ToString("dd.MM.yyyy");
                        worksheet.Cell(row, 2).Value = item.WeightKg;
                        row++;
                    }

                    worksheet.Columns().AdjustToContents();
                    worksheet.RangeUsed().Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                    worksheet.RangeUsed().Style.Border.InsideBorder = XLBorderStyleValues.Thin;
                    workbook.SaveAs(sfd.FileName);
                }
                MessageBox.Show("Отчет по весу сохранен!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка экспорта: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        void Diagram3Excel()
        {
            DateTime start = DpStart.SelectedDate.Value.Date;
            DateTime end = DpEnd.SelectedDate.Value.Date.AddDays(1);

            var data = Core.kursEntities.SleepLogs
                .Where(s => s.UserID == Core.user.UserId && s.SleepDate >= start && s.SleepDate < end)
                .OrderBy(s => s.SleepDate)
                .ToList();

            if (data.Count == 0)
            {
                ShowWarning("Нет данных для выгрузки.");
                return;
            }

            var sfd = new SaveFileDialog
            {
                Filter = "Документ Excel (*.xlsx)|*.xlsx",
                FileName = $"Отчет_Сон_{start:yyyy-MM-dd}_{end:yyyy-MM-dd}"
            };

            if (sfd.ShowDialog() != true) return;

            try
            {
                using (var workbook = new XLWorkbook())
                {
                    var worksheet = workbook.Worksheets.Add("Качество сна");

                    worksheet.Cell(1, 1).Value = "Дата";
                    worksheet.Cell(1, 2).Value = "Оценка сна (0-10)";
                    worksheet.Cell(1, 3).Value = "Примечание";

                    var headerRange = worksheet.Range("A1:C1");
                    headerRange.Style.Font.Bold = true;
                    headerRange.Style.Fill.BackgroundColor = XLColor.LightGray;

                    int row = 2;
                    foreach (var item in data)
                    {
                        worksheet.Cell(row, 1).Value = item.SleepDate.ToString("dd.MM.yyyy");
                        worksheet.Cell(row, 2).Value = item.QualityScore;
                        worksheet.Cell(row, 3).Value = item.Notes ?? ""; // Если есть комментарий

                        // Красим оценку
                        if (item.QualityScore <= 4)
                            worksheet.Cell(row, 2).Style.Font.FontColor = XLColor.Red;
                        else if (item.QualityScore >= 8)
                            worksheet.Cell(row, 2).Style.Font.FontColor = XLColor.Green;

                        row++;
                    }

                    worksheet.Columns().AdjustToContents();
                    worksheet.RangeUsed().Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                    worksheet.RangeUsed().Style.Border.InsideBorder = XLBorderStyleValues.Thin;
                    workbook.SaveAs(sfd.FileName);
                }
                MessageBox.Show("Отчет по сну сохранен!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка экспорта: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}