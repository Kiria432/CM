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
    public partial class DataSubjectsPage : Page
    {
        private List<DataSubject> _allSubjects = new List<DataSubject>();
        private string _searchText = string.Empty;

        public DataSubjectsPage()
        {
            InitializeComponent();
            Loaded += DataSubjectsPage_Loaded;
            ApplyPermissions();  // Применяем права при загрузке
        }

        private void ApplyPermissions()
        {
            // Показываем/скрываем кнопки
            btnAddSubject.Visibility = RoleHelper.CanEdit ? Visibility.Visible : Visibility.Collapsed;
        }

        private async void DataSubjectsPage_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadSubjects();
        }

        private async System.Threading.Tasks.Task LoadSubjects()
        {
            try
            {
                string sql = @"
                    SELECT id, last_name, first_name, middle_name, birth_date,
                           passport_series, passport_number, passport_issued_by, passport_issue_date,
                           registration_address, phone, email, created_at, updated_at
                    FROM ""KiryakovaPRB"".data_subject
                    ORDER BY last_name, first_name";

                _allSubjects = await System.Threading.Tasks.Task.Run(() =>
                    Entity.Execute<DataSubject>(sql, Array.Empty<NpgsqlParameter>()));

                ApplyFilter();
                UpdateStatistics();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ApplyFilter()
        {
            if (string.IsNullOrWhiteSpace(_searchText))
            {
                dgSubjects.ItemsSource = _allSubjects;
            }
            else
            {
                string searchLower = _searchText.ToLower();
                var filtered = _allSubjects.Where(s =>
                    (s.LastName?.ToLower().Contains(searchLower) ?? false) ||
                    (s.FirstName?.ToLower().Contains(searchLower) ?? false) ||
                    (s.MiddleName?.ToLower().Contains(searchLower) ?? false) ||
                    (s.Phone?.ToLower().Contains(searchLower) ?? false) ||
                    (s.Email?.ToLower().Contains(searchLower) ?? false)
                ).ToList();

                dgSubjects.ItemsSource = filtered;
            }

            var itemsCount = (dgSubjects.ItemsSource as IEnumerable<object>)?.Count() ?? 0;
            bool hasData = itemsCount > 0;

            dgSubjects.Visibility = hasData ? Visibility.Visible : Visibility.Collapsed;
            NoDataBorder.Visibility = hasData ? Visibility.Collapsed : Visibility.Visible;
        }

        private void UpdateStatistics()
        {
            int total = _allSubjects.Count;
            int filtered = (dgSubjects.ItemsSource as IEnumerable<object>)?.Count() ?? 0;

            if (string.IsNullOrWhiteSpace(_searchText))
            {
                lblStats.Text = $"📊 Всего: {total} субъектов";
            }
            else
            {
                lblStats.Text = $"📊 Найдено: {filtered} из {total} субъектов";
            }
        }

        private void txtSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            _searchText = txtSearch.Text;
            ApplyFilter();
            UpdateStatistics();
        }

        private void btnClearSearch_Click(object sender, RoutedEventArgs e)
        {
            txtSearch.Text = string.Empty;
            _searchText = string.Empty;
            ApplyFilter();
            UpdateStatistics();
        }

        private void btnRefresh_Click(object sender, RoutedEventArgs e)
        {
            LoadSubjects();
        }

        private void btnAddSubject_Click(object sender, RoutedEventArgs e)
        {
            // Только Admin и Operator могут добавлять
            if (!RoleHelper.CanEdit)
            {
                MessageBox.Show("У вас нет прав на добавление субъектов", "Доступ запрещён",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            OpenSubjectCard(null, false);
        }

        private void btnViewSubject_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var subject = button?.Tag as DataSubject;
            if (subject != null)
            {
                // При просмотре readOnly = true для всех, кроме Admin/Operator?
                // Auditor видит только в режиме чтения
                bool readOnly = RoleHelper.IsAuditor || !RoleHelper.CanEdit;
                OpenSubjectCard(subject, readOnly);
            }
        }

        private void btnEditSubject_Click(object sender, RoutedEventArgs e)
        {
            // Только Admin и Operator могут редактировать
            if (!RoleHelper.CanEdit)
            {
                MessageBox.Show("У вас нет прав на редактирование", "Доступ запрещён",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var button = sender as Button;
            var subject = button?.Tag as DataSubject;
            if (subject != null)
            {
                OpenSubjectCard(subject, false);
            }
        }

        private async void btnDeleteSubject_Click(object sender, RoutedEventArgs e)
        {
            // Только Admin может удалять
            if (!RoleHelper.CanDelete)
            {
                MessageBox.Show("У вас нет прав на удаление. Только администратор может удалять субъектов.",
                    "Доступ запрещён", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var button = sender as Button;
            var subject = button?.Tag as DataSubject;

            if (subject == null) return;

            bool hasActiveConsents = await CheckActiveConsents(subject.Id);

            if (hasActiveConsents)
            {
                MessageBox.Show(
                    $"Нельзя удалить субъекта «{subject.LastName} {subject.FirstName}», так как у него есть активные согласия.",
                    "Невозможно удалить",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            var result = MessageBox.Show(
                $"Вы уверены, что хотите удалить субъекта «{subject.LastName} {subject.FirstName}»?",
                "Подтверждение удаления",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                await DeleteSubject(subject.Id);
                await LoadSubjects();
            }
        }

        private void dgSubjects_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Не используется
        }

        private void OpenSubjectCard(DataSubject? subject, bool readOnly = false)
        {
            var cardPage = new DataSubjectCardPage(subject, readOnly);
            cardPage.DataChanged += async (s, e) => await LoadSubjects();
            NavigationService?.Navigate(cardPage);
        }

        private async System.Threading.Tasks.Task<bool> CheckActiveConsents(int subjectId)
        {
            try
            {
                string sql = @"
                    SELECT COUNT(*) 
                    FROM ""KiryakovaPRB"".consent 
                    WHERE subject_id = @subjectId AND status = 'active'";

                var parameter = new NpgsqlParameter("@subjectId", subjectId);
                long count = await System.Threading.Tasks.Task.Run(() =>
                    Entity.NumExecute(sql, parameter));

                return count > 0;
            }
            catch
            {
                return true;
            }
        }

        private async System.Threading.Tasks.Task DeleteSubject(int subjectId)
        {
            try
            {
                string sql = "DELETE FROM \"KiryakovaPRB\".data_subject WHERE id = @id";
                var parameter = new NpgsqlParameter("@id", subjectId);

                int result = await System.Threading.Tasks.Task.Run(() =>
                    Entity.ExecuteNonQuery(sql, parameter));

                if (result > 0)
                {
                    MessageBox.Show("Субъект успешно удалён", "Успех",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    MessageBox.Show("Ошибка при удалении", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка удаления: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}