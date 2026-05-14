using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Consent_Manager.Helpers;
using Consent_Manager.Infrastructure;
using Consent_Manager.Models;
using Npgsql;

namespace Consent_Manager.Pages
{
    public partial class DataCategoriesPage : Page
    {
        private List<DataCategory> _categories = new();

        public DataCategoriesPage()
        {
            InitializeComponent();
            Loaded += DataCategoriesPage_Loaded;
            ApplyPermissions();
        }

        private void ApplyPermissions()
        {
            // Только администратор может управлять категориями
            bool isAdmin = RoleHelper.IsAdmin;
            btnAdd.IsEnabled = isAdmin;
            // Кнопки в таблице проверят права в обработчиках
        }

        private async void DataCategoriesPage_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadCategories();
        }

        private async System.Threading.Tasks.Task LoadCategories()
        {
            try
            {
                string sql = "SELECT * FROM \"KiryakovaPRB\".data_category ORDER BY id";
                _categories = await Entity.ExecuteAsync<DataCategory>(sql);
                dgCategories.ItemsSource = _categories;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки категорий: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnAdd_Click(object sender, RoutedEventArgs e)
        {
            if (!RoleHelper.IsAdmin)
            {
                MessageBox.Show("Доступ запрещён. Только администратор может добавлять категории.", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            OpenCategoryEditor(null);
        }

        private void btnEdit_Click(object sender, RoutedEventArgs e)
        {
            if (!RoleHelper.IsAdmin)
            {
                MessageBox.Show("Доступ запрещён. Только администратор может редактировать категории.", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            var button = sender as Button;
            var category = button?.Tag as DataCategory;
            if (category != null)
                OpenCategoryEditor(category);
        }

        private async void btnDelete_Click(object sender, RoutedEventArgs e)
        {
            if (!RoleHelper.IsAdmin)
            {
                MessageBox.Show("Доступ запрещён. Только администратор может удалять категории.", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            var button = sender as Button;
            var category = button?.Tag as DataCategory;
            if (category == null) return;

            // Проверяем, используется ли категория в согласиях или в привязке к целям
            string checkSql = @"
                SELECT COUNT(*) FROM (
                    SELECT 1 FROM ""KiryakovaPRB"".consent_data_category WHERE category_id = @id
                    UNION ALL
                    SELECT 1 FROM ""KiryakovaPRB"".purpose_data_category WHERE category_id = @id
                ) AS usage";
            var param = new NpgsqlParameter("@id", category.Id);
            long count = await Entity.NumExecuteAsync(checkSql, param);

            if (count > 0)
            {
                MessageBox.Show($"Невозможно удалить категорию «{category.Name}», так как она используется в согласиях или привязана к целям.",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var result = MessageBox.Show($"Вы уверены, что хотите удалить категорию «{category.Name}»?", "Подтверждение",
                MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    string deleteSql = "DELETE FROM \"KiryakovaPRB\".data_category WHERE id = @id";
                    var delParam = new NpgsqlParameter("@id", category.Id);
                    int rows = await Entity.ExecuteNonQueryAsync(deleteSql, delParam);
                    if (rows > 0)
                    {
                        await LoadCategories();
                        MessageBox.Show("Категория удалена.", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    else
                    {
                        MessageBox.Show("Ошибка при удалении.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void OpenCategoryEditor(DataCategory? category)
        {
            var editor = new DataCategoryEditorWindow(category);
            editor.Owner = Window.GetWindow(this);
            editor.ShowDialog();
            if (editor.DialogResult == true)
                LoadCategories(); // Обновить список
        }
    }
}