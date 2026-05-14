using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Consent_Manager.Helpers;
using Consent_Manager.Infrastructure;
using Npgsql;

namespace Consent_Manager.Pages
{
    public partial class DestructionPage : Page
    {
        private List<ConsentForDestruction> _consents = new();
        private bool _isUpdatingSelection = false;

        public DestructionPage()
        {
            InitializeComponent();
            Loaded += DestructionPage_Loaded;
            ApplyPermissions();
        }

        private void ApplyPermissions()
        {
            // Только администратор может уничтожать (по ТЗ - специалист по защите данных)
            bool isAdmin = RoleHelper.IsAdmin;
            btnDestroy.IsEnabled = isAdmin;
            if (!isAdmin)
                ShowError("Доступ запрещён. Только администратор может уничтожать согласия.");
        }

        private async void DestructionPage_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadConsentsForDestruction();
        }

        private async System.Threading.Tasks.Task LoadConsentsForDestruction()
        {
            try
            {
                // Согласия подлежат уничтожению, если:
                // - статус 'expired' или 'revoked'
                // - и прошло 3 года после expiration_date (для expired) или revocation_date (для revoked)
                string sql = @"
                    SELECT 
                        c.id as consent_id,
                        c.subject_id,
                        c.purpose_id,
                        c.status,
                        c.expiration_date,
                        c.revocation_date,
                        c.destruction_date,
                        c.destruction_act_id,
                        s.last_name,
                        s.first_name,
                        s.middle_name,
                        p.name as purpose_name,
                        CASE 
                            WHEN c.status = 'expired' THEN c.expiration_date + INTERVAL '3 years'
                            WHEN c.status = 'revoked' THEN c.revocation_date + INTERVAL '3 years'
                            ELSE NULL
                        END as destroy_after_date
                    FROM ""KiryakovaPRB"".consent c
                    JOIN ""KiryakovaPRB"".data_subject s ON c.subject_id = s.id
                    JOIN ""KiryakovaPRB"".processing_purpose p ON c.purpose_id = p.id
                    WHERE (c.status = 'expired' OR c.status = 'revoked')
                      AND c.destruction_date IS NULL  -- ещё не уничтожено
                      AND (
                          (c.status = 'expired' AND c.expiration_date + INTERVAL '3 years' <= CURRENT_DATE)
                          OR
                          (c.status = 'revoked' AND c.revocation_date + INTERVAL '3 years' <= CURRENT_DATE)
                      )
                    ORDER BY destroy_after_date";

                var dt = await Entity.GetDataTableAsync(sql);
                _consents.Clear();
                foreach (System.Data.DataRow row in dt.Rows)
                {
                    _consents.Add(new ConsentForDestruction
                    {
                        ConsentId = Convert.ToInt32(row["consent_id"]),
                        SubjectId = Convert.ToInt32(row["subject_id"]),
                        SubjectFullName = $"{row["last_name"]} {row["first_name"]} {row["middle_name"]}".Trim(),
                        PurposeName = row["purpose_name"]?.ToString() ?? "",
                        Status = row["status"]?.ToString() ?? "",
                        ExpirationDate = row["expiration_date"] == DBNull.Value ? null : DateOnly.FromDateTime(Convert.ToDateTime(row["expiration_date"])),
                        RevocationDate = row["revocation_date"] == DBNull.Value ? null : DateOnly.FromDateTime(Convert.ToDateTime(row["revocation_date"])),
                        DestroyAfterDate = DateOnly.FromDateTime(Convert.ToDateTime(row["destroy_after_date"])),
                        IsSelected = false
                    });
                }

                dgConsents.ItemsSource = _consents;
                UpdateSelectAllCheckBox();
                lblError.Visibility = Visibility.Collapsed;
                lblSuccess.Visibility = Visibility.Collapsed;
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка загрузки списка: {ex.Message}");
            }
        }

        private void UpdateSelectAllCheckBox()
        {
            if (_consents.Count == 0)
            {
                if (chkSelectAll != null)
                    chkSelectAll.IsChecked = false;
                return;
            }
            var allSelected = _consents.All(c => c.IsSelected);
            var anySelected = _consents.Any(c => c.IsSelected);
            chkSelectAll.IsChecked = allSelected ? true : anySelected ? (bool?)null : false;
        }

        private void chkSelectAll_Click(object sender, RoutedEventArgs e)
        {
            if (_isUpdatingSelection) return;
            bool selectAll = chkSelectAll.IsChecked == true;
            foreach (var c in _consents)
                c.IsSelected = selectAll;
            dgConsents.Items.Refresh();
        }

        private async void btnDestroy_Click(object sender, RoutedEventArgs e)
        {
            var selected = _consents.Where(c => c.IsSelected).ToList();
            if (selected.Count == 0)
            {
                ShowError("Выберите хотя бы одно согласие для уничтожения");
                return;
            }

            string actNumber = txtActNumber.Text.Trim();
            if (string.IsNullOrWhiteSpace(actNumber))
            {
                ShowError("Введите номер акта уничтожения");
                return;
            }

            if (dpActDate.SelectedDate == null)
            {
                ShowError("Выберите дату акта");
                return;
            }

            var result = MessageBox.Show(
                $"Вы уверены, что хотите уничтожить {selected.Count} согласие(й)?\n" +
                "Данное действие необратимо. Будет создан акт уничтожения.",
                "Подтверждение уничтожения",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes) return;

            btnDestroy.IsEnabled = false;
            btnDestroy.Content = "Уничтожение...";

            try
            {
                // Начинаем транзакцию
                using var connection = DBconn.CreateConnection();
                using var transaction = await connection.BeginTransactionAsync();

                try
                {
                    // 1. Создаём акт уничтожения
                    string insertActSql = @"
                        INSERT INTO ""KiryakovaPRB"".destruction_act (number, date, description, created_by, created_at)
                        VALUES (@number, @date, @description, @userId, CURRENT_TIMESTAMP)
                        RETURNING id";
                    using var actCmd = new NpgsqlCommand(insertActSql, connection, transaction);
                    actCmd.Parameters.AddWithValue("@number", actNumber);
                    actCmd.Parameters.AddWithValue("@date", DateOnly.FromDateTime(dpActDate.SelectedDate.Value));
                    actCmd.Parameters.AddWithValue("@description", string.IsNullOrWhiteSpace(txtDescription.Text) ? DBNull.Value : (object)txtDescription.Text);
                    actCmd.Parameters.AddWithValue("@userId", App.CurrentUser?.Id ?? (object)DBNull.Value);
                    int actId = Convert.ToInt32(await actCmd.ExecuteScalarAsync());

                    // 2. Обновляем каждое согласие: проставляем destruction_date и destruction_act_id
                    string updateConsentSql = @"
                        UPDATE ""KiryakovaPRB"".consent 
                        SET destruction_date = @destructionDate, destruction_act_id = @actId, updated_at = CURRENT_TIMESTAMP
                        WHERE id = @consentId";
                    foreach (var consent in selected)
                    {
                        using var updateCmd = new NpgsqlCommand(updateConsentSql, connection, transaction);
                        updateCmd.Parameters.AddWithValue("@destructionDate", DateOnly.FromDateTime(DateTime.Now));
                        updateCmd.Parameters.AddWithValue("@actId", actId);
                        updateCmd.Parameters.AddWithValue("@consentId", consent.ConsentId);
                        await updateCmd.ExecuteNonQueryAsync();
                    }

                    // 3. Аудит: запись в audit_log для каждого уничтоженного согласия
                    string auditSql = @"
                        INSERT INTO ""KiryakovaPRB"".audit_log
                        (consent_id, subject_id, event_type, event_timestamp, user_id, comment)
                        VALUES (@consentId, @subjectId, 'DESTROY', CURRENT_TIMESTAMP, @userId, @comment)";
                    foreach (var consent in selected)
                    {
                        using var auditCmd = new NpgsqlCommand(auditSql, connection, transaction);
                        auditCmd.Parameters.AddWithValue("@consentId", consent.ConsentId);
                        auditCmd.Parameters.AddWithValue("@subjectId", consent.SubjectId);
                        auditCmd.Parameters.AddWithValue("@userId", App.CurrentUser?.Id ?? (object)DBNull.Value);
                        auditCmd.Parameters.AddWithValue("@comment", $"Уничтожено по акту №{actNumber} от {dpActDate.SelectedDate:dd.MM.yyyy}");
                        await auditCmd.ExecuteNonQueryAsync();
                    }

                    await transaction.CommitAsync();

                    ShowSuccess($"Уничтожено {selected.Count} согласие(й). Акт №{actNumber} создан.");

                    // Очистить форму и обновить список
                    txtActNumber.Text = "";
                    txtDescription.Text = "";
                    dpActDate.SelectedDate = DateTime.Now;
                    await LoadConsentsForDestruction();
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    throw new Exception($"Ошибка в транзакции: {ex.Message}", ex);
                }
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка уничтожения: {ex.Message}");
            }
            finally
            {
                btnDestroy.IsEnabled = true;
                btnDestroy.Content = "🗑️ Уничтожить выбранные и создать акт";
            }
        }

        private async void btnRefresh_Click(object sender, RoutedEventArgs e)
        {
            await LoadConsentsForDestruction();
            ShowSuccess("Список обновлён");
        }

        private void ShowError(string message)
        {
            lblError.Text = message;
            lblError.Visibility = Visibility.Visible;
            lblSuccess.Visibility = Visibility.Collapsed;
        }

        private void ShowSuccess(string message)
        {
            lblSuccess.Text = message;
            lblSuccess.Visibility = Visibility.Visible;
            lblError.Visibility = Visibility.Collapsed;
        }
    }

    // Класс для отображения согласия в таблице
    public class ConsentForDestruction : INotifyPropertyChanged
    {
        public int ConsentId { get; set; }
        public int SubjectId { get; set; }
        public string SubjectFullName { get; set; } = string.Empty;
        public string PurposeName { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public DateOnly? ExpirationDate { get; set; }
        public DateOnly? RevocationDate { get; set; }
        public DateOnly DestroyAfterDate { get; set; }

        private bool _isSelected;
        public bool IsSelected
        {
            get => _isSelected;
            set
            {
                _isSelected = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSelected)));
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
    }
}