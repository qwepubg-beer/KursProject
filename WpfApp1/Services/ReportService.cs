using ClosedXML.Excel;
using System;
using System.Collections.Generic;
using System.Linq;
using WpfApp1;
using WpfApp1.res;

namespace WpfApp1
{
    public static class ReportService
    {
        /// <summary>
        /// Формирует Excel-отчёт за дату и возвращает путь сохранённого файла.
        /// Если path == null — сохраняет в «Мои документы».
        /// </summary>
        public static string GenerateDailyReport(int userId, DateTime date, string path = null)
        {
            var dayStart = date.Date;
            var dayEnd = dayStart.AddDays(1);

            // ============ Данные ============
            var meals = Core.kursEntities.Meal_Foods
    .Include("Foods")
    .Where(mf => mf.Meal.ClientID == Core.user.UserId
              && mf.Meal.Date >= dayStart
              && mf.Meal.Date < dayEnd)
    .ToList();
            var program = Core.kursEntities.TrainingPrograms
                .Where(p => p.ClientID == userId)
                .OrderByDescending(p => p.StartDate)
                .FirstOrDefault();

            ProgramDays todayDay = null;
            List<ProgramExercises> exercises = new List<ProgramExercises>();
            if (program != null && program.StartDate.Date <= date.Date)
            {
                var days = Core.kursEntities.ProgramDays
                    .Include("ProgramExercises.Exercises")
                    .Where(d => d.ProgramId == program.ProgramId)
                    .OrderBy(d => d.DayNumber)
                    .ToList();

                if (days.Count > 0)
                {
                    int idx = (date.Date - program.StartDate.Date).Days % days.Count;
                    todayDay = days[idx];
                    exercises = todayDay.SortedExercises.ToList();
                }
            }

            var target = Core.kursEntities.NutritionTargets
                .Where(t => t.UserID == userId
                         && t.ValidFrom <= date.Date
                         && (!t.ValidTo.HasValue || date.Date <= t.ValidTo.Value))
                .OrderByDescending(t => t.ValidFrom)
                .FirstOrDefault();

            var sleep = Core.kursEntities.SleepLogs
                .Where(s => s.UserID == userId
                         && s.SleepDate >= dayStart && s.SleepDate < dayEnd)
                .FirstOrDefault();

            double intake = Function.CalorIcintake(userId, date);
            if (Core.profile == null) Core.SelectProfile();
            double bmr = Function.BMR(Core.profile);
            double act = Function.ActivityCalories(userId, date);
            double burned = bmr + act;

            // БЖУ по продуктам
            double prot = 0, fat = 0, carbs = 0;
            foreach (var mf in meals)
            {
                if (mf.Foods == null) continue;
                double k = (mf.WeightInG ?? 0) / 100.0;
                prot += mf.Foods.ProteinG * k;
                fat += mf.Foods.FatG * k;
                carbs += mf.Foods.CarbsG * k;
            }
            double kcalCalc = prot * 4 + fat * 9 + carbs * 4;

            // ============ Построение книги ============
            using (var wb = new XLWorkbook())
            {
                var ws = wb.Worksheets.Add("Отчёт " + date.ToString("yyyy-MM-dd"));
                int row = 1;

                // Заголовок
                ws.Cell(row, 1).Value = "Отчёт за " + date.ToString("dd.MM.yyyy");
                ws.Range(row, 1, row, 5).Merge();
                ws.Cell(row, 1).Style
                    .Font.SetBold().Font.SetFontSize(16)
                    .Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                row += 2;

                // ===== 1. Продукты =====
                WriteSectionHeader(ws, ref row, "Съедено сегодня", 1, 4);

                WriteTableHeader(ws, row++, new[] { "Продукт", "Вес, г", "Ккал", "Приём" });
                if (meals.Count == 0)
                {
                    ws.Cell(row, 1).Value = "Записей нет";
                    ws.Cell(row, 1).Style.Font.SetItalic();
                    row++;
                }
                else
                {
                    foreach (var mf in meals)
                    {
                        ws.Cell(row, 1).Value = mf.FoodName;
                        ws.Cell(row, 2).Value = (double)(mf.WeightInG ?? 0);
                        ws.Cell(row, 3).Value = Math.Round(mf.CaloriesDisplay, 1);
                        ws.Cell(row, 4).Value = mf.Meal?.MealType ?? ""; // если есть поле — иначе оставьте пустым
                        row++;
                    }
                }
                row++;

                // ===== 2. Тренировка =====
                WriteSectionHeader(ws, ref row, "Тренировка", 1, 5);

                ws.Cell(row, 1).Value = todayDay != null
                    ? "Сегодня: " + todayDay.DisplayTitle
                    : "Сегодня тренировки нет";
                ws.Range(row, 1, row, 5).Merge();
                ws.Cell(row, 1).Style.Font.SetItalic();
                row++;

                if (exercises.Count > 0)
                {
                    WriteTableHeader(ws, row++, new[]
                        { "№", "Упражнение", "Подходы × Повторы", "%1ПМ", "Отдых" });

                    foreach (var ex in exercises)
                    {
                        ws.Cell(row, 1).Value = ex.OrderIndex;
                        ws.Cell(row, 2).Value = ex.ExerciseName;
                        ws.Cell(row, 3).Value = ex.SetsReps;
                        ws.Cell(row, 4).Value = ex.WeightDisplay;
                        ws.Cell(row, 5).Value = ex.RestDisplay;
                        row++;
                    }
                }
                row++;

                // ===== 3. Питание =====
                WriteSectionHeader(ws, ref row, "Питание", 1, 4);

                WriteTableHeader(ws, row++, new[] { "Нутриент", "Съедено", "Цель", "Статус" });
                WriteMacroRow(ws, ref row, "Белки, г", prot, target?.ProteinTargetG ?? 0);
                WriteMacroRow(ws, ref row, "Жиры, г", fat, target?.FatTargetG ?? 0);
                WriteMacroRow(ws, ref row, "Углеводы, г", carbs, target?.CarbsTargetG ?? 0);
                WriteMacroRow(ws, ref row, "Калории", kcalCalc, target?.CalculatedCalories ?? 0);
                row++;

                // ===== 4. День =====
                WriteSectionHeader(ws, ref row, "Данные за день", 1, 2);

                WriteKeyValue(ws, ref row, "Сон", sleep != null
                    ? sleep.QualityScore + " / 10"
                    : "нет записи");
                WriteKeyValue(ws, ref row, "Получено", intake.ToString("0") + " ккал");
                WriteKeyValue(ws, ref row, "BMR", bmr.ToString("0") + " ккал");
                WriteKeyValue(ws, ref row, "Активность", act.ToString("0") + " ккал");
                WriteKeyValue(ws, ref row, "Потрачено", burned.ToString("0") + " ккал");
                WriteKeyValue(ws, ref row, "Баланс", (intake - burned).ToString("0") + " ккал");

                // Автоширина и общая рамка
                ws.Columns(1, 6).AdjustToContents();
                if (path == null)
                {
                    path = System.IO.Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                        $"report_{userId}_{date:yyyyMMdd}.xlsx");
                }

                // Если файл занят (открыт в Excel) — сохраняем с суффиксом
                path = EnsureWritablePath(path);

                wb.SaveAs(path);
            }

            return path;
        }

        // ============ Хелперы ============

        private static void WriteSectionHeader(IXLWorksheet ws, ref int row,
            string title, int colFrom, int colTo)
        {
            ws.Cell(row, colFrom).Value = title;
            ws.Range(row, colFrom, row, colTo).Merge();
            ws.Range(row, colFrom, row, colTo).Style
                .Font.SetBold().Font.SetFontSize(12)
                .Fill.SetBackgroundColor(XLColor.FromArgb(0xDD, 0xEB, 0xF7))
                .Border.SetOutsideBorder(XLBorderStyleValues.Thin);
            row++;
        }

        private static void WriteTableHeader(IXLWorksheet ws, int row, string[] headers)
        {
            for (int i = 0; i < headers.Length; i++)
            {
                ws.Cell(row, i + 1).Value = headers[i];
                ws.Cell(row, i + 1).Style
                    .Font.SetBold()
                    .Fill.SetBackgroundColor(XLColor.FromArgb(0xF2, 0xF2, 0xF2))
                    .Border.SetOutsideBorder(XLBorderStyleValues.Thin)
                    .Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
            }
        }

        private static void WriteMacroRow(IXLWorksheet ws, ref int row,
            string name, double consumed, int targetValue)
        {
            ws.Cell(row, 1).Value = name;
            ws.Cell(row, 2).Value = Math.Round(consumed, 1);
            ws.Cell(row, 3).Value = targetValue;

            string status;
            XLColor color;
            if (targetValue <= 0)
            {
                status = "цель не задана";
                color = XLColor.LightGray;
            }
            else if (consumed >= targetValue)
            {
                status = "норма";
                color = XLColor.FromArgb(0xC8, 0xE6, 0xC9);
            }
            else
            {
                status = "недостаточно";
                color = XLColor.FromArgb(0xFF, 0xC7, 0xCE);
            }

            ws.Cell(row, 4).Value = status;
            ws.Range(row, 1, row, 4).Style
                .Border.SetOutsideBorder(XLBorderStyleValues.Thin);
            ws.Range(row, 1, row, 4).Style.Fill.BackgroundColor = color;
            row++;
        }

        private static void WriteKeyValue(IXLWorksheet ws, ref int row,
            string key, string value)
        {
            ws.Cell(row, 1).Value = key;
            ws.Cell(row, 2).Value = value;
            ws.Range(row, 1, row, 2).Style
                .Border.SetOutsideBorder(XLBorderStyleValues.Thin);
            ws.Cell(row, 1).Style.Font.SetBold();
            row++;
        }

        private static string EnsureWritablePath(string path)
        {
            if (!System.IO.File.Exists(path)) return path;

            try
            {
                using (var fs = new System.IO.FileStream(path,
                    System.IO.FileMode.Open,
                    System.IO.FileAccess.ReadWrite,
                    System.IO.FileShare.None))
                { /* файл свободен */ }
                return path;
            }
            catch
            {
                var dir = System.IO.Path.GetDirectoryName(path);
                var name = System.IO.Path.GetFileNameWithoutExtension(path);
                var ext = System.IO.Path.GetExtension(path);
                return System.IO.Path.Combine(dir,
                    $"{name}_{DateTime.Now:HHmmss}{ext}");
            }
        }
    }
}