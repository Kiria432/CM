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
    public partial class ProcessingPurposesPage : Page
    {
        private List<ProcessingPurpose> _purposes = new();

        public ProcessingPurposesPage()
        {
            InitializeComponent();
            Loaded += ProcessingPurposesPage_Loaded;
            ApplyPermissions();
        }

        private void ApplyPermissions()
        {
            // Только администратор может управлять целями
            bool isAdmin = RoleHelper.IsAdmin;
            btnAdd.IsEnabled = isAdmin;
            // В DataGrid кнопки будут работать, но проверка повторится в обработчиках
        }

        private async void ProcessingPurposesPage_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadPurposes();
        }

        private async System.Threading.Tasks.Task LoadPurposes()
        {
            try
            {
                string sql = "SELECT * FROM \"KiryakovaPRB\".processing_purpose ORDER BY id";
                _purposes = await Entity.ExecuteAsync<ProcessingPurpose>(sql);
                dgPurposes.ItemsSource = _purposes;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки целей: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void dgPurposes_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Не используется
        }

        private void btnAdd_Click(object sender, RoutedEventArgs e)
        {
            if (!RoleHelper.IsAdmin)
            {
                MessageBox.Show("Доступ запрещён. Только администратор может добавлять цели.", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            OpenPurposeEditor(null);
        }

        private void btnEdit_Click(object sender, RoutedEventArgs e)
        {
            if (!RoleHelper.IsAdmin)
            {
                MessageBox.Show("Доступ запрещён. Только администратор может редактировать цели.", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            var button = sender as Button;
            var purpose = button?.Tag as ProcessingPurpose;
            if (purpose != null)
                OpenPurposeEditor(purpose);
        }

        private async void btnDelete_Click(object sender, RoutedEventArgs e)
        {
            if (!RoleHelper.IsAdmin)
            {
                MessageBox.Show("Доступ запрещён. Только администратор может удалять цели.", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            var button = sender as Button;
            var purpose = button?.Tag as ProcessingPurpose;
            if (purpose == null) return;

            // Проверяем, есть ли согласия с этой целью
            string checkSql = "SELECT COUNT(*) FROM \"KiryakovaPRB\".consent WHERE purpose_id = @purposeId";
            var param = new NpgsqlParameter("@purposeId", purpose.Id);
            long count = await Entity.NumExecuteAsync(checkSql, param);

            if (count > 0)
            {
                MessageBox.Show($"Невозможно удалить цель «{purpose.Name}», так как с ней связано {count} согласие(й).",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var result = MessageBox.Show($"Вы уверены, что хотите удалить цель «{purpose.Name}»?", "Подтверждение",
                MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    string deleteSql = "DELETE FROM \"KiryakovaPRB\".processing_purpose WHERE id = @id";
                    var delParam = new NpgsqlParameter("@id", purpose.Id);
                    int rows = await Entity.ExecuteNonQueryAsync(deleteSql, delParam);
                    if (rows > 0)
                    {
                        await LoadPurposes();
                        MessageBox.Show("Цель удалена.", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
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

        private void OpenPurposeEditor(ProcessingPurpose? purpose)
        {
            var editor = new ProcessingPurposeEditorWindow(purpose);
            editor.Owner = Window.GetWindow(this);
            editor.ShowDialog();
            if (editor.DialogResult == true)
                LoadPurposes(); // Обновить список
        }
    }
}