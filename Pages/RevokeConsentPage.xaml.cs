using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using Consent_Manager.Helpers;
using Consent_Manager.Infrastructure;
using Consent_Manager.Models;
using Npgsql;

namespace Consent_Manager.Pages
{
    public partial class RevokeConsentPage : Page
    {
        private List<SubjectSearchResult> _subjects = new();
        private DataSubject? _selectedSubject;
        private ConsentInfo? _selectedConsent;

        public RevokeConsentPage()
        {
            InitializeComponent();
            Loaded += RevokeConsentPage_Loaded;
            ApplyPermissions();
        }

        private void ApplyPermissions()
        {
            if (!RoleHelper.CanEdit) // Только Admin и Operator могут отзывать
            {
                btnRevoke.IsEnabled = false;
                txtSearch.IsEnabled = false;
                dgSubjects.IsEnabled = false;
                dgConsents.IsEnabled = false;
                lblError.Text = "У вас нет прав на отзыв согласий";
                lblError.Visibility = Visibility.Visible;
            }
        }

        private void RevokeConsentPage_Loaded(object sender, RoutedEventArgs e)
        {
            dpRevocationDate.SelectedDate = DateTime.Now;
        }

        private async void btnSearch_Click(object sender, RoutedEventArgs e)
        {
            string search = txtSearch.Text.Trim();
            if (string.IsNullOrEmpty(search))
            {
                dgSubjects.ItemsSource = null;
                lblSearchStatus.Text = "Введите текст для поиска";
                return;
            }

            try
            {
                string sql = @"
                    SELECT id, last_name, first_name, middle_name, phone, email
                    FROM ""KiryakovaPRB"".data_subject
                    WHERE last_name ILIKE @search OR first_name ILIKE @search 
                       OR phone ILIKE @search OR email ILIKE @search
                    ORDER BY last_name, first_name";

                var param = new NpgsqlParameter("@search", $"%{search}%");
                _subjects = await System.Threading.Tasks.Task.Run(() => Entity.Execute<SubjectSearchResult>(sql, param));

                dgSubjects.ItemsSource = _subjects;
                lblSearchStatus.Text = _subjects.Any() ? $"Найдено: {_subjects.Count}" : "Ничего не найдено";
                _selectedSubject = null;
                dgConsents.ItemsSource = null;
                EnableRevokeButton(false);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка поиска: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void dgSubjects_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var selected = dgSubjects.SelectedItem as SubjectSearchResult;
            if (selected == null) return;

            // Загружаем полные данные субъекта
            string sql = "SELECT * FROM \"KiryakovaPRB\".data_subject WHERE id = @id";
            var param = new NpgsqlParameter("@id", selected.Id);
            var subjects = await System.Threading.Tasks.Task.Run(() => Entity.Execute<DataSubject>(sql, param));
            _selectedSubject = subjects.FirstOrDefault();

            if (_selectedSubject != null)
            {
                await LoadActiveConsents(_selectedSubject.Id);
            }
        }

        private async System.Threading.Tasks.Task LoadActiveConsents(int subjectId)
        {
            try
            {
                string sql = @"
                    SELECT c.id, c.consent_date, c.expiration_date, c.is_indefinite,
                           p.name as purpose_name
                    FROM ""KiryakovaPRB"".consent c
                    JOIN ""KiryakovaPRB"".processing_purpose p ON c.purpose_id = p.id
                    WHERE c.subject_id = @subjectId AND c.status = 'active'
                    ORDER BY c.consent_date DESC";

                var param = new NpgsqlParameter("@subjectId", subjectId);
                var consents = await System.Threading.Tasks.Task.Run(() => Entity.Execute<ConsentInfo>(sql, param));

                if (consents.Any())
                {
                    dgConsents.ItemsSource = consents;
                    lblNoActive.Visibility = Visibility.Collapsed;
                }
                else
                {
                    dgConsents.ItemsSource = null;
                    lblNoActive.Visibility = Visibility.Visible;
                }
                _selectedConsent = null;
                EnableRevokeButton(false);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки согласий: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void dgConsents_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            _selectedConsent = dgConsents.SelectedItem as ConsentInfo;
            EnableRevokeButton(_selectedConsent != null);
        }

        private void EnableRevokeButton(bool enabled)
        {
            btnRevoke.IsEnabled = enabled && !string.IsNullOrWhiteSpace(txtRevocationReason.Text);
        }

        private void txtRevocationReason_TextChanged(object sender, TextChangedEventArgs e)
        {
            EnableRevokeButton(_selectedConsent != null && !string.IsNullOrWhiteSpace(txtRevocationReason.Text));
        }

        private async void btnRevoke_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedConsent == null || _selectedSubject == null)
            {
                ShowError("Выберите согласие для отзыва");
                return;
            }

            if (string.IsNullOrWhiteSpace(txtRevocationReason.Text))
            {
                ShowError("Укажите причину отзыва");
                return;
            }

            var result = MessageBox.Show(
                $"Вы уверены, что хотите отозвать согласие №{_selectedConsent.Id}?\n" +
                $"Субъект: {_selectedSubject.LastName} {_selectedSubject.FirstName}\n" +
                $"Цель: {_selectedConsent.PurposeName}\n\n" +
                $"После отзыва обработка данных по этому согласию должна быть прекращена.",
                "Подтверждение отзыва",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes) return;

            btnRevoke.IsEnabled = false;
            btnRevoke.Content = "Обработка...";

            try
            {
                // Получаем текущие данные согласия для аудита
                string getConsentSql = "SELECT * FROM \"KiryakovaPRB\".consent WHERE id = @id";
                var paramId = new NpgsqlParameter("@id", _selectedConsent.Id);
                var oldConsent = await System.Threading.Tasks.Task.Run(() => Entity.Execute<Consent>(getConsentSql, paramId));
                var oldData = oldConsent.FirstOrDefault();

                // Обновляем статус согласия
                string updateSql = @"
                    UPDATE ""KiryakovaPRB"".consent 
                    SET status = 'revoked', 
                        revocation_date = @revocationDate,
                        revocation_reason = @reason,
                        revocation_comment = @comment,
                        updated_at = CURRENT_TIMESTAMP
                    WHERE id = @id";

                var parameters = new[]
                {
                    new NpgsqlParameter("@id", _selectedConsent.Id),
                    new NpgsqlParameter("@revocationDate", DateOnly.FromDateTime(dpRevocationDate.SelectedDate ?? DateTime.Now)),
                    new NpgsqlParameter("@reason", txtRevocationReason.Text.Trim()),
                    new NpgsqlParameter("@comment", string.IsNullOrWhiteSpace(txtComment.Text) ? DBNull.Value : (object)txtComment.Text.Trim())
                };

                int rows = await System.Threading.Tasks.Task.Run(() => Entity.ExecuteNonQuery(updateSql, parameters));

                if (rows > 0)
                {
                    // Аудит: запись в audit_log
                    string auditSql = @"
                        INSERT INTO ""KiryakovaPRB"".audit_log
                        (consent_id, subject_id, event_type, event_timestamp, user_id, old_value_json, new_value_json, comment)
                        VALUES (@consentId, @subjectId, 'REVOKE', CURRENT_TIMESTAMP, @userId, @oldJson, @newJson, @comment)";

                    var oldJson = oldData != null ? JsonSerializer.Serialize(new { oldData.Status, oldData.RevocationDate, oldData.RevocationReason }) : "{}";
                    var newJson = JsonSerializer.Serialize(new { status = "revoked", revocation_date = dpRevocationDate.SelectedDate, reason = txtRevocationReason.Text });

                    var auditParams = new[]
                    {
                        new NpgsqlParameter("@consentId", _selectedConsent.Id),
                        new NpgsqlParameter("@subjectId", _selectedSubject.Id),
                        new NpgsqlParameter("@userId", App.CurrentUser?.Id ?? (object)DBNull.Value),
                        new NpgsqlParameter("@oldJson", oldJson),
                        new NpgsqlParameter("@newJson", newJson),
                        new NpgsqlParameter("@comment", $"Отзыв согласия. Причина: {txtRevocationReason.Text}")
                    };
                    await System.Threading.Tasks.Task.Run(() => Entity.ExecuteNonQuery(auditSql, auditParams));

                    MessageBox.Show($"Согласие №{_selectedConsent.Id} успешно отозвано.\n" +
                                    "В реальной системе здесь должен быть сигнал в смежные системы (CRM, 1С) о прекращении обработки.",
                                    "Отзыв выполнен",
                                    MessageBoxButton.OK,
                                    MessageBoxImage.Information);

                    // Обновить список активных согласий
                    await LoadActiveConsents(_selectedSubject.Id);
                    _selectedConsent = null;
                    txtRevocationReason.Text = "";
                    txtComment.Text = "";
                    dpRevocationDate.SelectedDate = DateTime.Now;
                    EnableRevokeButton(false);
                }
                else
                {
                    ShowError("Не удалось обновить статус согласия");
                }
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка при отзыве: {ex.Message}");
            }
            finally
            {
                btnRevoke.IsEnabled = true;
                btnRevoke.Content = "🔴 Зафиксировать отзыв";
            }
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            NavigationService?.GoBack();
        }

        private void ShowError(string message)
        {
            lblError.Text = message;
            lblError.Visibility = Visibility.Visible;
        }

        private void HideError()
        {
            lblError.Visibility = Visibility.Collapsed;
        }

        // DTO для поиска субъектов
        private class SubjectSearchResult
        {
            public int Id { get; set; }
            public string LastName { get; set; } = string.Empty;
            public string FirstName { get; set; } = string.Empty;
            public string? MiddleName { get; set; }
            public string? Phone { get; set; }
            public string? Email { get; set; }
        }

        // DTO для отображения активных согласий
        private class ConsentInfo
        {
            public int Id { get; set; }
            public DateTime ConsentDate { get; set; }
            public DateTime? ExpirationDate { get; set; }
            public bool IsIndefinite { get; set; }
            public string PurposeName { get; set; } = string.Empty;

            public string ExpirationDateDisplay => IsIndefinite ? "Бессрочно" : (ExpirationDate?.ToString("dd.MM.yyyy") ?? "—");
        }
    }
}