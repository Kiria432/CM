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
    public partial class ConsentTemplatesPage : Page
    {
        private List<ProcessingPurpose> _purposes = new();
        private List<TemplateDisplay> _allTemplates = new();
        private int? _selectedPurposeId = null;

        public ConsentTemplatesPage()
        {
            InitializeComponent();
            Loaded += ConsentTemplatesPage_Loaded;
            ApplyPermissions();
        }

        private void ApplyPermissions()
        {
            bool isAdmin = RoleHelper.IsAdmin;
            btnAdd.IsEnabled = isAdmin;
        }

        private async void ConsentTemplatesPage_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadPurposes();
            await LoadTemplates();
        }

        private async System.Threading.Tasks.Task LoadPurposes()
        {
            try
            {
                string sql = "SELECT id, name FROM \"KiryakovaPRB\".processing_purpose WHERE is_active = true ORDER BY name";
                var dt = await Entity.GetDataTableAsync(sql);
                _purposes = new List<ProcessingPurpose>();
                foreach (System.Data.DataRow row in dt.Rows)
                {
                    _purposes.Add(new ProcessingPurpose
                    {
                        Id = Convert.ToInt32(row["id"]),
                        Name = row["name"]?.ToString() ?? ""
                    });
                }
                _purposes.Insert(0, new ProcessingPurpose { Id = 0, Name = "-- Все цели --" });
                cmbPurposeFilter.ItemsSource = _purposes;
                cmbPurposeFilter.SelectedValue = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки целей: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async System.Threading.Tasks.Task LoadTemplates()
        {
            try
            {
                string sql = @"
            SELECT t.id, t.purpose_id, t.version, t.text, t.is_current, t.created_at,
                   p.name as purpose_name
            FROM ""KiryakovaPRB"".consent_template t
            JOIN ""KiryakovaPRB"".processing_purpose p ON t.purpose_id = p.id";

                if (_selectedPurposeId.HasValue && _selectedPurposeId.Value > 0)
                    sql += " WHERE t.purpose_id = @purposeId";
                sql += " ORDER BY t.purpose_id, t.created_at DESC";

                var parameters = new List<NpgsqlParameter>();
                if (_selectedPurposeId.HasValue && _selectedPurposeId.Value > 0)
                    parameters.Add(new NpgsqlParameter("@purposeId", _selectedPurposeId.Value));

                var dt = await Entity.GetDataTableAsync(sql, parameters.ToArray());
                _allTemplates = new List<TemplateDisplay>();
                foreach (System.Data.DataRow row in dt.Rows)
                {
                    var display = new TemplateDisplay
                    {
                        Id = Convert.ToInt32(row["id"]),
                        PurposeId = Convert.ToInt32(row["purpose_id"]),
                        PurposeName = row["purpose_name"]?.ToString() ?? "",
                        Version = row["version"]?.ToString() ?? "",
                        IsCurrent = Convert.ToBoolean(row["is_current"]),
                        FullText = row["text"]?.ToString() ?? ""
                    };
                    display.TextShort = display.FullText.Length > 50 ? display.FullText.Substring(0, 50) + "..." : display.FullText;
                    _allTemplates.Add(display);
                }
                dgTemplates.ItemsSource = _allTemplates;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки шаблонов: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }   

        private void CmbPurposeFilter_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cmbPurposeFilter.SelectedValue is int id)
            {
                _selectedPurposeId = id == 0 ? null : id;
                LoadTemplates();
            }
        }

        private void btnAdd_Click(object sender, RoutedEventArgs e)
        {
            if (!RoleHelper.IsAdmin)
            {
                MessageBox.Show("Доступ запрещён. Только администратор может добавлять шаблоны.", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            OpenTemplateEditor(null);
        }

        private void btnEdit_Click(object sender, RoutedEventArgs e)
        {
            if (!RoleHelper.IsAdmin)
            {
                MessageBox.Show("Доступ запрещён. Только администратор может редактировать шаблоны.", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            var button = sender as Button;
            var template = button?.Tag as TemplateDisplay;
            if (template != null)
            {
                var fullTemplate = new ConsentTemplate
                {
                    Id = template.Id,
                    PurposeId = template.PurposeId,
                    Version = template.Version,
                    Text = template.FullText,
                    IsCurrent = template.IsCurrent
                };
                OpenTemplateEditor(fullTemplate);
            }
        }

        private async void btnDelete_Click(object sender, RoutedEventArgs e)
        {
            if (!RoleHelper.IsAdmin)
            {
                MessageBox.Show("Доступ запрещён. Только администратор может удалять шаблоны.", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            var button = sender as Button;
            var template = button?.Tag as TemplateDisplay;
            if (template == null) return;

            // Проверяем, используется ли шаблон в согласиях
            string checkSql = "SELECT COUNT(*) FROM \"KiryakovaPRB\".consent WHERE template_id = @id";
            var param = new NpgsqlParameter("@id", template.Id);
            long count = await Entity.NumExecuteAsync(checkSql, param);

            if (count > 0)
            {
                MessageBox.Show($"Невозможно удалить шаблон версии {template.Version}, так как он используется в {count} согласии(ях).",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var result = MessageBox.Show($"Вы уверены, что хотите удалить шаблон версии {template.Version} для цели «{template.PurposeName}»?",
                "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    string deleteSql = "DELETE FROM \"KiryakovaPRB\".consent_template WHERE id = @id";
                    var delParam = new NpgsqlParameter("@id", template.Id);
                    int rows = await Entity.ExecuteNonQueryAsync(deleteSql, delParam);
                    if (rows > 0)
                    {
                        await LoadTemplates();
                        MessageBox.Show("Шаблон удалён.", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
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

        private void OpenTemplateEditor(ConsentTemplate? template)
        {
            var editor = new ConsentTemplateEditorWindow(template);
            editor.Owner = Window.GetWindow(this);
            editor.ShowDialog();
            if (editor.DialogResult == true)
                LoadTemplates();
        }

        private class TemplateDisplay
        {
            public int Id { get; set; }
            public int PurposeId { get; set; }
            public string PurposeName { get; set; } = string.Empty;
            public string Version { get; set; } = string.Empty;
            public string TextShort { get; set; } = string.Empty;
            public string FullText { get; set; } = string.Empty;
            public bool IsCurrent { get; set; }
        }
    }
}