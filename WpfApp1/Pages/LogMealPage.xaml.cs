using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using static WpfApp1.Services.MessedgeHelper;
using WpfApp1.res;

namespace WpfApp1.Pages
{
    /// <summary>
    /// Логика взаимодействия для LogMealPage.xaml
    /// </summary>
    public partial class LogMealPage : Page
    {
        ObservableCollection<Foods> FoodList { get; set; }
        Foods food=null;
        Meal newMeal = null;
        public LogMealPage()
        {
            InitializeComponent();
            LoadData();
            TypeProductComboBox.ItemsSource = Core.kursEntities.FoodCategories.ToList();
        }
        void LoadData()
        {
            FoodList = new ObservableCollection<Foods>(Core.kursEntities.Foods.Where(a=>a.IsActive).ToList());
            ProductList.ItemsSource = FoodList;
            ChoosingProduct.Text = "Выбрано: ";
        }
        private void SearchBtn_Click(object sender, RoutedEventArgs e)
        {
            ProductList.ItemsSource = Core.kursEntities.Foods.Where(a => a.Name.Contains(TextSearch.Text)).ToList();
        }
        private void ResetBtn_Click(object sender, RoutedEventArgs e)
        {
            TextSearch.Text = "";
            TypeProductComboBox.SelectedItem = null;
            SortComboBox.SelectedItem = null;
            LoadData();
        }

        private void ChooseFoodBtn_Click(object sender, RoutedEventArgs e)
        {
            if (ProductList.SelectedItem != null)
            { 
                food = (Foods)ProductList.SelectedItem;
                ChoosingProduct.Text = "Выбрано: "+food.Name;
            }
        }
        void CreateMeal()
        {
            newMeal = new Meal()
            {
                ClientID = Core.user.UserId,
                Date = DateTime.Now
            };

            Core.kursEntities.Meal.Add(newMeal);
            Core.kursEntities.SaveChanges();
        }
        void CreateMealFood()
        {
            if (food == null)
            {
                ShowError("Пожалуйста, выберите продукт перед добавлением!");
                return;
            }

            if (int.TryParse(Quantity.Text, out int Q) && Q > 0)
            {
                Meal_Foods mealfood = new Meal_Foods()
                {
                    MealID = newMeal.MealId,
                    FoodID = food.FoodId,
                    WeightInG = Q
                };
                Core.kursEntities.Meal_Foods.Add(mealfood);
                Core.kursEntities.SaveChanges();
                ShowInfo("Данные сохранены!");
            }
            else
            {
                ShowError("Неверный формат количества грамм! Введите целое число больше нуля.");
            }
        }

        private void RecordBtn_Click(object sender, RoutedEventArgs e)
        {
            if (newMeal == null)
            {
                CreateMeal();
            }
            CreateMealFood();
            ClearFood();
        }
        private void ClearFood()
        {
            ChoosingProduct.Text = "Выбрано: ";
            ProductList.SelectedItem = null;
            Quantity.Clear();
        }
        private void TypeProductComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (TypeProductComboBox.SelectedItem != null)
            {
                FoodCategories g = TypeProductComboBox.SelectedItem as FoodCategories;
                ProductList.ItemsSource = FoodList.Where(b => b.CategoryId == g.CategoryId).ToList();
            }
        }

        private void SortComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            switch (SortComboBox.SelectedIndex)
            {
                case 0:
                    ProductList.ItemsSource = FoodList.OrderBy(b => b.Calories).ToList();
                    break;
                case 1:
                    ProductList.ItemsSource = FoodList.OrderByDescending(b => b.Calories).ToList();
                    break;
                case 2:
                    ProductList.ItemsSource = FoodList.OrderBy(b => b.Name).ToList();
                    break;
                default:
                    break;
            }
        }
    }
}
