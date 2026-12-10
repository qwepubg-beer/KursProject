using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using WpfApp1.Functions;
using WpfApp1.res;

namespace WpfApp1.Pages
{
    public partial class AdminExercisesPage : Page, ITrackChanges
    {
        public ObservableCollection<Exercises> ExerciseList { get; set; }
        public List<MuscleGroups> MuscleGroups { get; set; }
        private bool _isDirty = false;

        public AdminExercisesPage()
        {
            InitializeComponent();
            Loaded += (s, e) => LoadData();
        }

        private void LoadData()
        {
            // 1. Загружаем справочник групп мышц из БД
            MuscleGroups = Core.kursEntities.MuscleGroups.OrderBy(m => m.MuscleGroupId).ToList();

            // 2. Загружаем упражнения
            var dbExercises = Core.kursEntities.Exercises.ToList();

            foreach (var exe in dbExercises)
            {
                if (exe is INotifyPropertyChanged npc)
                {
                    npc.PropertyChanged -= Item_PropertyChanged;
                    npc.PropertyChanged += Item_PropertyChanged;
                }
            }

            ExerciseList = new ObservableCollection<Exercises>(dbExercises);
            ExerciseList.CollectionChanged += List_CollectionChanged;

            // Устанавливаем DataContext для привязки ComboBox
            this.DataContext = this;

            _isDirty = false;
        }

        public bool HasUnsavedChanges()
        {
            return _isDirty;
        }

        private void List_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            _isDirty = true;
            if (e.NewItems != null)
            {
                foreach (Exercises newExe in e.NewItems)
                {
                    if (newExe is INotifyPropertyChanged npc)
                    {
                        npc.PropertyChanged += Item_PropertyChanged;
                    }
                }
            }
        }

        private void Item_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            _isDirty = true;
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show("Сохранить все изменения?", "Подтверждение",
                MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    foreach (var exe in ExerciseList)
                    {
                        if (exe.ExerciseId == 0) // Новое упражнение
                        {
                            var newExe = new Exercises
                            {
                                Name = exe.Name,
                                Description = exe.Description,
                                MuscleGroupId = exe.MuscleGroupId,
                                ImagePath = exe.ImagePath,
                            };
                            Core.kursEntities.Exercises.Add(newExe);
                        }
                        else // Существующее упражнение
                        {
                            var existingExe = Core.kursEntities.Exercises.Find(exe.ExerciseId);
                            if (existingExe != null)
                            {
                                existingExe.Name = exe.Name;
                                existingExe.Description = exe.Description;
                                existingExe.MuscleGroupId = exe.MuscleGroupId;
                                existingExe.ImagePath = exe.ImagePath;
                            }
                        }
                    }
                    Core.kursEntities.SaveChanges();
                    LoadData();
                    MessageBox.Show("Сохранено успешно!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Ошибка сохранения: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }
        private void Add_Click(object sender, RoutedEventArgs e)
        {
            var newExe = new Exercises
            {
                Name = "Новое упражнение",
                Description = "",
                MuscleGroupId = MuscleGroups.FirstOrDefault()?.MuscleGroupId ?? 1,
            };

            ExerciseList.Add(newExe);
            ExercisesListView.SelectedItem = newExe;
            ExercisesListView.ScrollIntoView(newExe);
        }
    }
}