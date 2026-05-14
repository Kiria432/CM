using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using Consent_Manager.Infrastructure;
using Consent_Manager.Models;
using Npgsql;

namespace Consent_Manager.Pages
{
    public partial class ConsentTemplateEditorWindow : Window
    {
        private ConsentTemplate? _template;
        private bool _isNew;
        private List<ProcessingPurpose> _purposes = new();

        public ConsentTemplateEditorWindow(ConsentTemplate? template)
        {
            InitializeComponent();
            _template = template;
            _isNew = template == null;
            LoadPurposeList();
            if (_template != null)
                LoadTemplateData();
            else
                Title = "Новый шаблон согласия";
        }

        private async void LoadPurposeList()
        {
            try
            {
                string sql = "SELECT id, name FROM \"KiryakovaPRB\".processing_purpose WHERE is_active = true ORDER BY name";
                var dt = await Entity.GetDataTableAsync(sql);
                var purposes = new List<ProcessingPurpose>();
                foreach (System.Data.DataRow row in dt.Rows)
                {
                    purposes.Add(new ProcessingPurpose
                    {
                        Id = Convert.ToInt32(row["id"]),
                        Name = row["name"]?.ToString() ?? ""
                    });
                }
                _purposes = purposes;
                cmbPurpose.ItemsSource = _purposes;
                cmbPurpose.DisplayMemberPath = "Name";
                cmbPurpose.SelectedValuePath = "Id";

                if (_template != null)
                    cmbPurpose.SelectedValue = _template.PurposeId;
                else if (_purposes.Any())
                    cmbPurpose.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки целей: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadTemplateData()
        {
            Title = $"Редактирование шаблона - версия {_template!.Version}";
            txtVersion.Text = _template.Version;
            txtText.Text = _template.Text;
            chkIsCurrent.IsChecked = _template.IsCurrent;
        }

        private async void btnSave_Click(object sender, RoutedEventArgs e)
        {
            if (cmbPurpose.SelectedValue == null)
            {
                ShowError("Выберите цель обработки");
                return;
            }
            int purposeId = (int)cmbPurpose.SelectedValue;
            string version = txtVersion.Text.Trim();
            string text = txtText.Text.Trim();
            bool isCurrent = chkIsCurrent.IsChecked == true;

            if (string.IsNullOrWhiteSpace(version))
            {
                ShowError("Введите версию шаблона");
                return;
            }
            if (string.IsNullOrWhiteSpace(text))
            {
                ShowError("Введите текст согласия");
                return;
            }

            btnSave.IsEnabled = false;
            btnSave.Content = "Сохранение...";

            try
            {
                if (_isNew)
                {
                    // Проверка уникальности версии для этой цели
                    string checkSql = "SELECT COUNT(*) FROM \"KiryakovaPRB\".consent_template WHERE purpose_id = @purposeId AND version = @version";
                    var checkParams = new NpgsqlParameter[]
                    {
                        new NpgsqlParameter("@purposeId", purposeId),
                        new NpgsqlParameter("@version", version)
                    };
                    long exists = await Entity.NumExecuteAsync(checkSql, checkParams);
                    if (exists > 0)
                    {
                        ShowError("Шаблон с такой версией для данной цели уже существует");
                        return;
                    }

                    // Если новый шаблон становится текущим, снимаем флаг с других шаблонов этой цели
                    if (isCurrent)
                        await ResetCurrentFlag(purposeId, null);

                    string insertSql = @"
                        INSERT INTO ""KiryakovaPRB"".consent_template 
                        (purpose_id, version, text, is_current, created_at)
                        VALUES (@purposeId, @version, @text, @isCurrent, CURRENT_TIMESTAMP)";
                    var parameters = new NpgsqlParameter[]
                    {
                        new NpgsqlParameter("@purposeId", purposeId),
                        new NpgsqlParameter("@version", version),
                        new NpgsqlParameter("@text", text),
                        new NpgsqlParameter("@isCurrent", isCurrent)
                    };
                    int rows = await Entity.ExecuteNonQueryAsync(insertSql, parameters);
                    if (rows > 0)
                    {
                        DialogResult = true;
                        Close();
                    }
                    else
                    {
                        ShowError("Ошибка при добавлении шаблона");
                    }
                }
                else
                {
                    // Если меняется флаг текущей версии
                    if (isCurrent && !_template!.IsCurrent)
                        await ResetCurrentFlag(purposeId, _template.Id);

                    string updateSql = @"
                        UPDATE ""KiryakovaPRB"".consent_template 
                        SET version = @version, text = @text, is_current = @isCurrent
                        WHERE id = @id";
                    var parameters = new NpgsqlParameter[]
                    {
                        new NpgsqlParameter("@id", _template!.Id),
                        new NpgsqlParameter("@version", version),
                        new NpgsqlParameter("@text", text),
                        new NpgsqlParameter("@isCurrent", isCurrent)
                    };
                    int rows = await Entity.ExecuteNonQueryAsync(updateSql, parameters);
                    if (rows > 0)
                    {
                        DialogResult = true;
                        Close();
                    }
                    else
                    {
                        ShowError("Ошибка при обновлении шаблона");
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

        private async System.Threading.Tasks.Task ResetCurrentFlag(int purposeId, int? excludeId)
        {
            // Снимаем флаг is_current со всех шаблонов этой цели, кроме excludeId (если указан)
            string sql = @"UPDATE ""KiryakovaPRB"".consent_template SET is_current = false WHERE purpose_id = @purposeId";
            var parameters = new List<NpgsqlParameter> { new NpgsqlParameter("@purposeId", purposeId) };
            if (excludeId.HasValue)
            {
                sql += " AND id != @excludeId";
                parameters.Add(new NpgsqlParameter("@excludeId", excludeId.Value));
            }
            await Entity.ExecuteNonQueryAsync(sql, parameters.ToArray());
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