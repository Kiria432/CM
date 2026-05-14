using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using Consent_Manager.Infrastructure;
using Consent_Manager.Models;
using Microsoft.Win32;
using Npgsql;

namespace Consent_Manager.Pages
{
    public partial class AuditLogPage : Page
    {
        private List<AuditLogEntry> _allEntries = new List<AuditLogEntry>();
        private List<AuditLogEntry> _filteredEntries = new List<AuditLogEntry>();

        public AuditLogPage()
        {
            InitializeComponent();
            Loaded += AuditLogPage_Loaded;
        }

        private async void AuditLogPage_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadDataAsync();
            // Временная отладка (можно убрать после проверки)
            MessageBox.Show($"Загружено записей: {_allEntries.Count}", "Отладка", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private async Task LoadDataAsync()
        {
            try
            {
                string sql = @"
                    SELECT 
                        a.id,
                        a.consent_id,
                        a.subject_id,
                        a.event_type,
                        a.event_timestamp,
                        a.user_id,
                        a.old_value_json,
                        a.new_value_json,
                        a.comment,
                        COALESCE(u.full_name, 'Система') as user_name,
                        s.last_name,
                        s.first_name,
                        s.middle_name
                    FROM ""KiryakovaPRB"".audit_log a
                    LEFT JOIN ""KiryakovaPRB"".users u ON a.user_id = u.id
                    LEFT JOIN ""KiryakovaPRB"".data_subject s ON a.subject_id = s.id
                    ORDER BY a.event_timestamp DESC";

                _allEntries = await Task.Run(() => Entity.Execute<AuditLogEntry>(sql));

                ApplyFilters();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки журнала: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ApplyFilters()
        {
            var filtered = _allEntries.AsEnumerable();

            // Фильтр по субъекту (ФИО)
            string subjectSearch = txtSubjectSearch.Text?.Trim().ToLower();
            if (!string.IsNullOrEmpty(subjectSearch))
            {
                filtered = filtered.Where(e =>
                    (!string.IsNullOrEmpty(e.LastName) && e.LastName.ToLower().Contains(subjectSearch)) ||
                    (!string.IsNullOrEmpty(e.FirstName) && e.FirstName.ToLower().Contains(subjectSearch)) ||
                    (!string.IsNullOrEmpty(e.MiddleName) && e.MiddleName.ToLower().Contains(subjectSearch))
                );
            }

            // Фильтр по типу события
            if (cmbEventType.SelectedItem is ComboBoxItem selectedItem && selectedItem.Tag is string eventTypeTag && !string.IsNullOrEmpty(eventTypeTag))
            {
                filtered = filtered.Where(e => e.EventType != null && e.EventType.Equals(eventTypeTag, StringComparison.OrdinalIgnoreCase));
            }

            // Фильтр по пользователю
            string userSearch = txtUserSearch.Text?.Trim().ToLower();
            if (!string.IsNullOrEmpty(userSearch))
            {
                filtered = filtered.Where(e => e.UserName?.ToLower().Contains(userSearch) == true);
            }

            // Фильтр по дате "с"
            if (dpDateFrom.SelectedDate.HasValue)
            {
                DateTime fromDate = dpDateFrom.SelectedDate.Value.Date;
                filtered = filtered.Where(e => e.EventTimestamp.Date >= fromDate);
            }

            // Фильтр по дате "по"
            if (dpDateTo.SelectedDate.HasValue)
            {
                DateTime toDate = dpDateTo.SelectedDate.Value.Date.AddDays(1);
                filtered = filtered.Where(e => e.EventTimestamp.Date < toDate);
            }

            _filteredEntries = filtered.ToList();

            // Формируем представление для DataGrid
            var displayItems = _filteredEntries.Select(e => new
            {
                e.Id,
                EventTimestampStr = e.EventTimestamp.ToString("dd.MM.yyyy HH:mm:ss"),
                EventTypeDisplay = GetEventTypeDisplay(e.EventType),
                SubjectFullName = FormatSubjectName(e.LastName, e.FirstName, e.MiddleName),
                e.ConsentId,
                e.UserName,
                e.Comment,
                // Скрытые данные для деталей
                e.OldValueJson,
                e.NewValueJson,
                e.EventType
            }).ToList();

            dgAuditLog.ItemsSource = displayItems;
            lblStatus.Text = $"Загружено {_filteredEntries.Count} записей (всего {_allEntries.Count})";
        }

        private string GetEventTypeDisplay(string eventType)
        {
            return eventType?.ToUpper() switch
            {
                "CREATE" => "Создание",
                "UPDATE" => "Изменение",
                "REVOKE" => "Отзыв",
                "EXPIRE" => "Истечение",
                "DESTROY" => "Уничтожение",
                _ => eventType ?? "Неизвестно"
            };
        }

        private string FormatSubjectName(string lastName, string firstName, string middleName)
        {
            if (string.IsNullOrWhiteSpace(lastName) && string.IsNullOrWhiteSpace(firstName))
                return "—";

            string result = lastName ?? "";
            if (!string.IsNullOrWhiteSpace(firstName))
                result += " " + firstName;
            if (!string.IsNullOrWhiteSpace(middleName))
                result += " " + middleName;
            return result.Trim();
        }

        private void FilterChanged(object sender, EventArgs e)
        {
            ApplyFilters();
        }

        private void btnResetFilter_Click(object sender, RoutedEventArgs e)
        {
            txtSubjectSearch.Text = "";
            txtUserSearch.Text = "";
            cmbEventType.SelectedIndex = 0;
            dpDateFrom.SelectedDate = null;
            dpDateTo.SelectedDate = null;
            ApplyFilters();
        }

        private void dgAuditLog_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (dgAuditLog.SelectedItem == null) return;

            dynamic selected = dgAuditLog.SelectedItem;
            string oldJson = selected.OldValueJson;
            string newJson = selected.NewValueJson;
            string eventType = selected.EventType;
            string comment = selected.Comment;

            var detailsWindow = new Window
            {
                Title = "Детали события",
                Width = 700,
                Height = 500,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = Window.GetWindow(this),
                ResizeMode = ResizeMode.CanResize
            };

            var grid = new Grid();
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            // Заголовки
            var header = new TextBlock
            {
                Text = $"Тип события: {GetEventTypeDisplay(eventType)}\nКомментарий: {comment ?? "—"}",
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(10),
                TextWrapping = TextWrapping.Wrap
            };
            Grid.SetRow(header, 0);
            grid.Children.Add(header);

            // Панель "Было"
            var beforeLabel = new TextBlock
            {
                Text = "Состояние до изменения:",
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(10, 5, 10, 0)
            };
            var beforeBox = new TextBox
            {
                Text = FormatJson(oldJson),
                IsReadOnly = true,
                TextWrapping = TextWrapping.Wrap,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Margin = new Thickness(10, 0, 10, 5),
                FontFamily = new System.Windows.Media.FontFamily("Consolas"),
                FontSize = 12
            };
            Grid.SetRow(beforeLabel, 1);
            Grid.SetRow(beforeBox, 1);
            grid.Children.Add(beforeLabel);
            grid.Children.Add(beforeBox);

            // Панель "Стало"
            var afterLabel = new TextBlock
            {
                Text = "Состояние после изменения:",
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(10, 5, 10, 0)
            };
            var afterBox = new TextBox
            {
                Text = FormatJson(newJson),
                IsReadOnly = true,
                TextWrapping = TextWrapping.Wrap,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Margin = new Thickness(10, 0, 10, 5),
                FontFamily = new System.Windows.Media.FontFamily("Consolas"),
                FontSize = 12
            };
            Grid.SetRow(afterLabel, 2);
            Grid.SetRow(afterBox, 2);
            grid.Children.Add(afterLabel);
            grid.Children.Add(afterBox);

            detailsWindow.Content = grid;
            detailsWindow.ShowDialog();
        }

        private string FormatJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return "Нет данных";
            try
            {
                using var doc = System.Text.Json.JsonDocument.Parse(json);
                return System.Text.Json.JsonSerializer.Serialize(doc, new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
            }
            catch
            {
                return json;
            }
        }

        private void btnExport_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (_filteredEntries == null || _filteredEntries.Count == 0)
                {
                    MessageBox.Show("Нет данных для экспорта. Проверьте фильтры.", "Предупреждение",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                SaveFileDialog saveFileDialog = new SaveFileDialog
                {
                    Filter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*",
                    FileName = $"audit_log_{DateTime.Now:yyyyMMdd_HHmmss}.csv",
                    InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.Desktop)
                };

                if (saveFileDialog.ShowDialog() == true)
                {
                    string path = saveFileDialog.FileName;
                    ExportToCsv(path);

                    // Проверяем, создался ли файл и его размер
                    string message = $"Экспорт завершён.\nПуть: {path}";
                    if (System.IO.File.Exists(path))
                    {
                        var info = new System.IO.FileInfo(path);
                        message += $"\nРазмер: {info.Length} байт";
                        if (info.Length == 0)
                            message += "\nВНИМАНИЕ: Файл пуст!";
                    }
                    else
                    {
                        message += "\nВНИМАНИЕ: Файл не найден после записи!";
                    }
                    MessageBox.Show(message, "Экспорт", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка экспорта: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ExportToCsv(string filePath)
        {
            var sb = new StringBuilder();
            sb.AppendLine("ID;Дата и время;Тип события;Субъект;Согласие ID;Пользователь;Комментарий");
            foreach (var entry in _filteredEntries)
            {
                string subject = FormatSubjectName(entry.LastName, entry.FirstName, entry.MiddleName);
                // Экранируем точку с запятой в комментарии
                string comment = entry.Comment?.Replace(";", ",") ?? "";
                sb.AppendLine($"{entry.Id};{entry.EventTimestamp:dd.MM.yyyy HH:mm:ss};{GetEventTypeDisplay(entry.EventType)};{subject};{entry.ConsentId};{entry.UserName};{comment}");
            }
            // Сохраняем с BOM (UTF-8) для корректного открытия в Excel русской версии
            System.IO.File.WriteAllText(filePath, sb.ToString(), new System.Text.UTF8Encoding(true));
        }

        // Вспомогательный класс для маппинга запроса
        private class AuditLogEntry
        {
            public int Id { get; set; }
            public int? ConsentId { get; set; }
            public int? SubjectId { get; set; }
            public string EventType { get; set; }
            public DateTime EventTimestamp { get; set; }
            public int? UserId { get; set; }
            public string OldValueJson { get; set; }
            public string NewValueJson { get; set; }
            public string Comment { get; set; }
            public string UserName { get; set; }
            public string LastName { get; set; }
            public string FirstName { get; set; }
            public string MiddleName { get; set; }
        }
    }
}