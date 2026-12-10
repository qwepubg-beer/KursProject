using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using WpfApp1.res;
using System.Net.Mail;
namespace WpfApp1
{
    static internal class Function
    {
        //public const int CaloriesInProt = 4;
        //public const int CaloriesInFat = 10;
        //public const int CaloriesInCarb = 4;
        public static string GetHash(String password)
        {
            using (var hash = SHA1.Create())
            {
                return
                string.Concat(hash.ComputeHash(Encoding.UTF8.GetBytes(password)).Select(x =>x.ToString("X2")));
            }
        }
        public static bool IsEnter() => Core.user != null;

        public static bool IsValidEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return false;

            try
            {
                var mailAddress = new MailAddress(email);
                return mailAddress.Address == email;
            }
            catch
            {
                return false;
            }
        }
        private static int CalculateAge(DateTime birthDate)
        {
            DateTime today = DateTime.Today;
            int age = today.Year - birthDate.Year;
            if (birthDate.Date > today.AddYears(-age))
            {
                age--;
            }
            return age;
        }
        public static double CalorIcintake(int Userid)
        {
            DateTime todayStart = DateTime.Today;
            DateTime tomorrowStart = todayStart.AddDays(1);

            var total = Core.kursEntities.Meal.Where(m => m.ClientID == Userid && m.Date >= todayStart && m.Date < tomorrowStart).SelectMany(m => m.Meal_Foods).ToList();
            var Calories = 0.0;
            foreach (var a in total)
                Calories = a.Foods.Calories * a.WeightInG??0;
            return Calories;
        }

        public static double CalorIcintake(int userId, DateTime date)
        {
            DateTime dayStart = date.Date;
            DateTime dayEnd = dayStart.AddDays(1);

            var totalCalories = Core.kursEntities.Meal
                .Where(m => m.ClientID == userId && m.Date >= dayStart && m.Date < dayEnd)
                .SelectMany(m => m.Meal_Foods)
                .Where(mf => mf.Foods != null)
                // Добавляем (double?) перед всем выражением и ?? 0.0 в конце
                .Sum(mf => (double?)(
                    (((double?)mf.WeightInG ?? 0.0) / 100.0) *
                    (mf.Foods.ProteinG * 4 + mf.Foods.FatG * 9 + mf.Foods.CarbsG * 4)
                )) ?? 0.0;

            return totalCalories;
        }
        static public double BMR(UserProfiles profile)
        {
            if (profile == null)
                return 0;
            if (profile.WeightKg.HasValue && profile.HeightCm.HasValue && profile.BirthDate.HasValue)
            {
                int age = CalculateAge(profile.BirthDate.Value);
                if (age < 0) return 0;
                string gender = profile.Gender?.Trim().ToLower();
                if (gender == "м")
                {
                    return (10 * profile.WeightKg.Value) + (6.25 * profile.HeightCm.Value) - (5 * age) + 5;
                }
                else if (gender == "ж")
                {
                    return (10 * profile.WeightKg.Value) + (6.25 * profile.HeightCm.Value) - (5 * age) - 161;
                }
            }
            return 0;
        }
        public static double ActivityCalories(int userId, System.DateTime date)
        {
            var dayStart = date.Date;
            var dayEnd = dayStart.AddDays(1);
            double activitiesCalories = Core.kursEntities.UsersActivity
                .Where(a => a.UserID == userId && a.Date >= dayStart && a.Date < dayEnd)
                .Sum(a => (double?)a.Activity.MET * a.TimeMin) ?? 0.0;
            double workoutCalories = 0;
            if (HasWorkoutOnDate(userId, date))
            {
                double weight = Core.profile?.WeightKg ?? 70.0; 
                workoutCalories = 6.0 * weight * 1.0;
            }

            return activitiesCalories + workoutCalories;
        }
        public static ProgramDays GetWorkoutOnDate(int userId, DateTime date)
        {
            var program = Core.kursEntities.TrainingPrograms
                .Where(p => p.ClientID == userId)
                .OrderByDescending(p => p.StartDate)
                .FirstOrDefault();

            if (program == null || program.StartDate.Date > date.Date)
                return null;

            var days = Core.kursEntities.ProgramDays
                .Include("ProgramExercises.Exercises")
                .Where(d => d.ProgramId == program.ProgramId)
                .OrderBy(d => d.DayNumber)
                .ToList();

            if (days.Count == 0) return null;

            // Цикл: День 1 → День 2 → … → День N → День 1 → …
            int offset = (date.Date - program.StartDate.Date).Days;
            int index = offset % days.Count;
            var workoutDay = days[index];

            // Если в дне нет упражнений — считаем, что тренировки нет
            if (workoutDay.ProgramExercises == null || workoutDay.ProgramExercises.Count == 0)
                return null;

            return workoutDay;
        }
        public static bool HasWorkoutOnDate(int userId, DateTime date)
        {
            return GetWorkoutOnDate(userId, date) != null;
        }
    }
}

