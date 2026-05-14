using System;
using System.Windows;
using Consent_Manager.Infrastructure;
using Consent_Manager.Models;
using Npgsql;

namespace Consent_Manager.Pages
{
    public partial class ProcessingPurposeEditorWindow : Window
    {
        private ProcessingPurpose? _purpose;
        private bool _isNew;

        public ProcessingPurposeEditorWindow(ProcessingPurpose? purpose)
        {
            InitializeComponent();
            _purpose = purpose;
            _isNew = purpose == null;
            LoadPurposeData();
        }

        private void LoadPurposeData()
        {
            if (_purpose != null)
            {
                txtCode.Text = _purpose.Code;
                txtName.Text = _purpose.Name;
                txtLegalBasis.Text = _purpose.LegalBasis;
                Title = "Редактирование цели обработки";
            }
            else
            {
                Title = "Новая цель обработки";
            }
        }

        private async void btnSave_Click(object sender, RoutedEventArgs e)
        {
            string code = txtCode.Text.Trim();
            string name = txtName.Text.Trim();
            string legalBasis = txtLegalBasis.Text.Trim();

            if (string.IsNullOrWhiteSpace(code))
            {
                ShowError("Введите код цели");
                return;
            }
            if (string.IsNullOrWhiteSpace(name))
            {
                ShowError("Введите наименование цели");
                return;
            }

            btnSave.IsEnabled = false;
            btnSave.Content = "Сохранение...";

            try
            {
                if (_isNew)
                {
                    // Проверка уникальности кода
                    string checkSql = "SELECT COUNT(*) FROM \"KiryakovaPRB\".processing_purpose WHERE code = @code";
                    var checkParam = new NpgsqlParameter("@code", code);
                    long exists = await Entity.NumExecuteAsync(checkSql, checkParam);
                    if (exists > 0)
                    {
                        ShowError("Цель с таким кодом уже существует");
                        btnSave.IsEnabled = true;
                        btnSave.Content = "💾 Сохранить";
                        return;
                    }

                    string insertSql = @"
                        INSERT INTO ""KiryakovaPRB"".processing_purpose 
                        (code, name, legal_basis, is_active, created_by, created_at)
                        VALUES (@code, @name, @legalBasis, true, @userId, CURRENT_TIMESTAMP)";
                    var parameters = new[]
                    {
                        new NpgsqlParameter("@code", code),
                        new NpgsqlParameter("@name", name),
                        new NpgsqlParameter("@legalBasis", string.IsNullOrEmpty(legalBasis) ? DBNull.Value : (object)legalBasis),
                        new NpgsqlParameter("@userId", App.CurrentUser?.Id ?? (object)DBNull.Value)
                    };
                    int rows = await Entity.ExecuteNonQueryAsync(insertSql, parameters);
                    if (rows > 0)
                    {
                        DialogResult = true;
                        Close();
                    }
                    else
                    {
                        ShowError("Ошибка при добавлении цели");
                    }
                }
                else
                {
                    string updateSql = @"
                        UPDATE ""KiryakovaPRB"".processing_purpose 
                        SET code = @code, name = @name, legal_basis = @legalBasis
                        WHERE id = @id";
                    var parameters = new[]
                    {
                        new NpgsqlParameter("@id", _purpose!.Id),
                        new NpgsqlParameter("@code", code),
                        new NpgsqlParameter("@name", name),
                        new NpgsqlParameter("@legalBasis", string.IsNullOrEmpty(legalBasis) ? DBNull.Value : (object)legalBasis)
                    };
                    int rows = await Entity.ExecuteNonQueryAsync(updateSql, parameters);
                    if (rows > 0)
                    {
                        DialogResult = true;
                        Close();
                    }
                    else
                    {
                        ShowError("Ошибка при обновлении цели");
                    }
                }
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка: {ex.Message}");
            }
            finally
            {
                btnSave.IsEnabled = true;
                btnSave.Content = "💾 Сохранить";
            }
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void ShowError(string message)
        {
            lblError.Text = message;
            lblError.Visibility = Visibility.Visible;
        }
    }
}