using Consent_Manager.Infrastructure;
using Microsoft.Win32;
using Npgsql;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Xml.Linq;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace Consent_Manager.Pages
{
    public partial class ReportsPage : Page
    {
        private enum ReportType
        {
            SubjectHistory,
            ExpiringSoon,
            Revoked,
            Statistics,
            Roskomnadzor
        }

        private ReportType _currentReportType;
        private DataTable _currentData = new DataTable();

        public ReportsPage()
        {
            InitializeComponent();
        }

        private void ReportType_Checked(object sender, RoutedEventArgs e)
        {
            var rb = sender as RadioButton;
            if (rb?.Tag?.ToString() == "SubjectHistory") _currentReportType = ReportType.SubjectHistory;
            else if (rb?.Tag?.ToString() == "ExpiringSoon") _currentReportType = ReportType.ExpiringSoon;
            else if (rb?.Tag?.ToString() == "Revoked") _currentReportType = ReportType.Revoked;
            else if (rb?.Tag?.ToString() == "Statistics") _currentReportType = ReportType.Statistics;
            else if (rb?.Tag?.ToString() == "Roskomnadzor") _currentReportType = ReportType.Roskomnadzor;
            else return;

            BuildParameterPanel();
            bParameters.Visibility = Visibility.Visible;
            dgReport.ItemsSource = null;
            lblStatus.Text = "";
        }

        private void BuildParameterPanel()
        {
            spParameters.Children.Clear();

            switch (_currentReportType)
            {
                case ReportType.SubjectHistory:
                    CreateSubjectHistoryParams();
                    break;
                case ReportType.ExpiringSoon:
                    CreateExpiringParams();
                    break;
                case ReportType.Revoked:
                    CreateRevokedParams();
                    break;
                case ReportType.Statistics:
                    CreateStatisticsParams();
                    break;
                case ReportType.Roskomnadzor:
                    CreateRoskomnadzorParams();
                    break;
            }
        }

        // ------------------ Параметры для отчётов ------------------

        private void CreateSubjectHistoryParams()
        {
            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var lblSubject = new TextBlock { Text = "Субъект ПДн:", Margin = new Thickness(0, 5, 10, 5) };
            var cmbSubjects = new ComboBox { DisplayMemberPath = "FullName", SelectedValuePath = "Id", Width = 300, Height = 32 };
            cmbSubjects.SelectionChanged += (s, e) => { };
            Grid.SetRow(lblSubject, 0);
            Grid.SetColumn(lblSubject, 0);
            Grid.SetRow(cmbSubjects, 0);
            Grid.SetColumn(cmbSubjects, 1);
            grid.Children.Add(lblSubject);
            grid.Children.Add(cmbSubjects);

            var lblPeriod = new TextBlock { Text = "Период (опционально):", Margin = new Thickness(0, 5, 10, 5) };
            var periodPanel = new StackPanel { Orientation = Orientation.Horizontal };
            var dpFrom = new DatePicker { Width = 150, Margin = new Thickness(0, 0, 10, 0) };
            var dpTo = new DatePicker { Width = 150 };
            periodPanel.Children.Add(dpFrom);
            periodPanel.Children.Add(dpTo);
            Grid.SetRow(lblPeriod, 1);
            Grid.SetColumn(lblPeriod, 0);
            Grid.SetRow(periodPanel, 1);
            Grid.SetColumn(periodPanel, 1);
            grid.Children.Add(lblPeriod);
            grid.Children.Add(periodPanel);

            spParameters.Children.Add(grid);

            // Загружаем список субъектов
            LoadSubjectsIntoCombo(cmbSubjects);
        }

        private async void LoadSubjectsIntoCombo(ComboBox cmb)
        {
            try
            {
                string sql = "SELECT id, last_name, first_name, middle_name FROM \"KiryakovaPRB\".data_subject ORDER BY last_name";
                var subjects = await Entity.ExecuteAsync<SubjectSimple>(sql);
                var items = subjects.Select(s => new { s.Id, FullName = $"{s.LastName} {s.FirstName} {s.MiddleName}".Trim() }).ToList();
                cmb.ItemsSource = items;
                if (items.Any()) cmb.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки субъектов: {ex.Message}");
            }
        }

        private void CreateExpiringParams()
        {
            var panel = new StackPanel();
            panel.Children.Add(new TextBlock { Text = "Выберите интервал:" });
            var radio30 = new RadioButton { Content = "Следующие 30 дней", IsChecked = true, Tag = 30, Margin = new Thickness(0, 5, 0, 5) };
            var radio14 = new RadioButton { Content = "Следующие 14 дней", Tag = 14 };
            var radio7 = new RadioButton { Content = "Следующие 7 дней", Tag = 7 };
            var radioCustom = new RadioButton { Content = "Произвольный период:", Tag = 0 };
            var datePanel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(25, 0, 0, 0) };
            var dpFrom = new DatePicker { Width = 120, Margin = new Thickness(0, 0, 10, 0) };
            var dpTo = new DatePicker { Width = 120 };
            datePanel.Children.Add(new TextBlock { Text = "с", Margin = new Thickness(0, 0, 5, 0) });
            datePanel.Children.Add(dpFrom);
            datePanel.Children.Add(new TextBlock { Text = " по", Margin = new Thickness(10, 0, 5, 0) });
            datePanel.Children.Add(dpTo);
            datePanel.IsEnabled = false;
            radioCustom.Checked += (s, e) => datePanel.IsEnabled = true;
            radio30.Checked += (s, e) => datePanel.IsEnabled = false;
            radio14.Checked += (s, e) => datePanel.IsEnabled = false;
            radio7.Checked += (s, e) => datePanel.IsEnabled = false;

            panel.Children.Add(radio30);
            panel.Children.Add(radio14);
            panel.Children.Add(radio7);
            panel.Children.Add(radioCustom);
            panel.Children.Add(datePanel);

            spParameters.Children.Add(panel);
        }

        private void CreateRevokedParams()
        {
            var panel = new StackPanel();
            panel.Children.Add(new TextBlock { Text = "Период отзыва:" });
            var datePanel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 5, 0, 0) };
            var dpFrom = new DatePicker { Width = 150, Margin = new Thickness(0, 0, 10, 0) };
            var dpTo = new DatePicker { Width = 150 };
            datePanel.Children.Add(dpFrom);
            datePanel.Children.Add(dpTo);
            panel.Children.Add(datePanel);
            spParameters.Children.Add(panel);
        }

        private void CreateStatisticsParams()
        {
            var panel = new StackPanel();
            panel.Children.Add(new TextBlock { Text = "Группировка:" });
            var radioPurpose = new RadioButton { Content = "По целям обработки", IsChecked = true, Tag = "purpose" };
            var radioMonth = new RadioButton { Content = "По месяцам", Tag = "month" };
            var radioStatus = new RadioButton { Content = "По статусам", Tag = "status" };
            panel.Children.Add(radioPurpose);
            panel.Children.Add(radioMonth);
            panel.Children.Add(radioStatus);
            spParameters.Children.Add(panel);
        }

        private void CreateRoskomnadzorParams()
        {
            var panel = new StackPanel();
            panel.Children.Add(new TextBlock { Text = "Отчёт формируется за всё время. Включает:" });
            panel.Children.Add(new TextBlock { Text = "• Общее количество активных согласий", Margin = new Thickness(10, 5, 0, 0) });
            panel.Children.Add(new TextBlock { Text = "• Количество согласий по целям", Margin = new Thickness(10, 2, 0, 0) });
            panel.Children.Add(new TextBlock { Text = "• Количество отзывов за период", Margin = new Thickness(10, 2, 0, 0) });
            panel.Children.Add(new TextBlock { Text = "• Процент согласий с отдельным документом", Margin = new Thickness(10, 2, 0, 0) });
            spParameters.Children.Add(panel);
        }

        // ------------------ Генерация отчётов ------------------

        private async void btnGenerate_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                btnGenerate.IsEnabled = false;
                switch (_currentReportType)
                {
                    case ReportType.SubjectHistory:
                        await GenerateSubjectHistory();
                        break;
                    case ReportType.ExpiringSoon:
                        await GenerateExpiringSoon();
                        break;
                    case ReportType.Revoked:
                        await GenerateRevoked();
                        break;
                    case ReportType.Statistics:
                        await GenerateStatistics();
                        break;
                    case ReportType.Roskomnadzor:
                        await GenerateRoskomnadzor();
                        break;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка формирования отчёта: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                btnGenerate.IsEnabled = true;
            }
        }

        private async System.Threading.Tasks.Task GenerateSubjectHistory()
        {
            // Получаем выбранного субъекта
            var cmb = FindVisualChild<ComboBox>(spParameters);
            if (cmb?.SelectedValue == null)
            {
                MessageBox.Show("Выберите субъекта");
                return;
            }
            int subjectId = (int)cmb.SelectedValue;

            var dpFrom = FindVisualChild<DatePicker>(spParameters, 0);
            var dpTo = FindVisualChild<DatePicker>(spParameters, 1);

            string sql = @"
                SELECT c.id AS ""ID"", 
                       c.consent_date AS ""Дата получения"",
                       c.status AS ""Статус"",
                       CASE WHEN c.is_indefinite THEN 'Бессрочно' ELSE c.expiration_date::text END AS ""Срок действия"",
                       c.revocation_date AS ""Дата отзыва"",
                       c.revocation_reason AS ""Причина отзыва"",
                       p.name AS ""Цель обработки"",
                       c.acquisition_method AS ""Способ получения""
                FROM ""KiryakovaPRB"".consent c
                JOIN ""KiryakovaPRB"".processing_purpose p ON c.purpose_id = p.id
                WHERE c.subject_id = @subjectId";

            var parameters = new List<NpgsqlParameter> { new NpgsqlParameter("@subjectId", subjectId) };
            if (dpFrom?.SelectedDate != null)
            {
                sql += " AND c.consent_date >= @dateFrom";
                parameters.Add(new NpgsqlParameter("@dateFrom", DateOnly.FromDateTime(dpFrom.SelectedDate.Value)));
            }
            if (dpTo?.SelectedDate != null)
            {
                sql += " AND c.consent_date <= @dateTo";
                parameters.Add(new NpgsqlParameter("@dateTo", DateOnly.FromDateTime(dpTo.SelectedDate.Value)));
            }
            sql += " ORDER BY c.consent_date DESC";

            _currentData = await Entity.GetDataTableAsync(sql, parameters.ToArray());
            dgReport.ItemsSource = _currentData.DefaultView;
            lblStatus.Text = $"Найдено записей: {_currentData.Rows.Count}";
        }

        private async System.Threading.Tasks.Task GenerateExpiringSoon()
        {
            int days = 30;
            DateTime? fromDate = null, toDate = null;

            var panel = spParameters;
            var radio30 = FindVisualChild<RadioButton>(panel, r => r.Content?.ToString() == "Следующие 30 дней");
            var radio14 = FindVisualChild<RadioButton>(panel, r => r.Content?.ToString() == "Следующие 14 дней");
            var radio7 = FindVisualChild<RadioButton>(panel, r => r.Content?.ToString() == "Следующие 7 дней");
            var radioCustom = FindVisualChild<RadioButton>(panel, r => r.Content?.ToString() == "Произвольный период:");
            var datePanel = FindVisualChild<StackPanel>(panel, s => s.Children.OfType<DatePicker>().Any()) as StackPanel;
            var dpFrom = datePanel?.Children.OfType<DatePicker>().FirstOrDefault();
            var dpTo = datePanel?.Children.OfType<DatePicker>().LastOrDefault();

            if (radioCustom?.IsChecked == true && dpFrom != null && dpTo != null)
            {
                fromDate = dpFrom.SelectedDate;
                toDate = dpTo.SelectedDate;
            }
            else if (radio30?.IsChecked == true) days = 30;
            else if (radio14?.IsChecked == true) days = 14;
            else if (radio7?.IsChecked == true) days = 7;
            else days = 30;

            string sql = @"
                SELECT s.last_name || ' ' || s.first_name AS ""Субъект"",
                       s.phone AS ""Телефон"",
                       s.email AS ""Email"",
                       p.name AS ""Цель"",
                       c.expiration_date AS ""Истекает"",
                       (c.expiration_date - CURRENT_DATE) AS ""Дней осталось""
                FROM ""KiryakovaPRB"".consent c
                JOIN ""KiryakovaPRB"".data_subject s ON c.subject_id = s.id
                JOIN ""KiryakovaPRB"".processing_purpose p ON c.purpose_id = p.id
                WHERE c.status = 'active' AND c.is_indefinite = false AND c.expiration_date IS NOT NULL";

            if (fromDate.HasValue && toDate.HasValue)
            {
                sql += " AND c.expiration_date BETWEEN @from AND @to";
                _currentData = await Entity.GetDataTableAsync(sql,
                    new NpgsqlParameter("@from", DateOnly.FromDateTime(fromDate.Value)),
                    new NpgsqlParameter("@to", DateOnly.FromDateTime(toDate.Value)));
            }
            else
            {
                sql += " AND c.expiration_date <= CURRENT_DATE + @days AND c.expiration_date >= CURRENT_DATE";
                _currentData = await Entity.GetDataTableAsync(sql, new NpgsqlParameter("@days", days));
            }

            dgReport.ItemsSource = _currentData.DefaultView;
            lblStatus.Text = $"Истекающих согласий: {_currentData.Rows.Count}";
        }

        private async System.Threading.Tasks.Task GenerateRevoked()
        {
            var dpFrom = FindVisualChild<DatePicker>(spParameters, 0);
            var dpTo = FindVisualChild<DatePicker>(spParameters, 1);

            string sql = @"
                SELECT s.last_name || ' ' || s.first_name AS ""Субъект"",
                       p.name AS ""Цель"",
                       c.revocation_date AS ""Дата отзыва"",
                       c.revocation_reason AS ""Причина"",
                       u.full_name AS ""Отозвал""
                FROM ""KiryakovaPRB"".consent c
                JOIN ""KiryakovaPRB"".data_subject s ON c.subject_id = s.id
                JOIN ""KiryakovaPRB"".processing_purpose p ON c.purpose_id = p.id
                LEFT JOIN ""KiryakovaPRB"".users u ON c.created_by = u.id
                WHERE c.status = 'revoked'";

            var parameters = new List<NpgsqlParameter>();
            if (dpFrom?.SelectedDate != null)
            {
                sql += " AND c.revocation_date >= @from";
                parameters.Add(new NpgsqlParameter("@from", DateOnly.FromDateTime(dpFrom.SelectedDate.Value)));
            }
            if (dpTo?.SelectedDate != null)
            {
                sql += " AND c.revocation_date <= @to";
                parameters.Add(new NpgsqlParameter("@to", DateOnly.FromDateTime(dpTo.SelectedDate.Value)));
            }
            sql += " ORDER BY c.revocation_date DESC";

            _currentData = await Entity.GetDataTableAsync(sql, parameters.ToArray());
            dgReport.ItemsSource = _currentData.DefaultView;
            lblStatus.Text = $"Отозванных согласий: {_currentData.Rows.Count}";
        }

        private async System.Threading.Tasks.Task GenerateStatistics()
        {
            string groupBy = "purpose";
            var radioGroup = spParameters.Children.OfType<RadioButton>().FirstOrDefault(r => r.IsChecked == true);
            if (radioGroup?.Tag != null) groupBy = radioGroup.Tag.ToString();

            string sql = "";
            if (groupBy == "purpose")
            {
                sql = @"
                    SELECT p.name AS ""Цель обработки"", 
                           COUNT(c.id) AS ""Количество согласий""
                    FROM ""KiryakovaPRB"".processing_purpose p
                    LEFT JOIN ""KiryakovaPRB"".consent c ON p.id = c.purpose_id
                    GROUP BY p.id, p.name
                    ORDER BY ""Количество согласий"" DESC";
            }
            else if (groupBy == "month")
            {
                sql = @"
                    SELECT TO_CHAR(c.consent_date, 'YYYY-MM') AS ""Месяц"",
                           COUNT(*) AS ""Количество""
                    FROM ""KiryakovaPRB"".consent c
                    GROUP BY TO_CHAR(c.consent_date, 'YYYY-MM')
                    ORDER BY ""Месяц""";
            }
            else // status
            {
                sql = @"
                    SELECT status AS ""Статус"",
                           COUNT(*) AS ""Количество""
                    FROM ""KiryakovaPRB"".consent
                    GROUP BY status";
            }
            _currentData = await Entity.GetDataTableAsync(sql);
            dgReport.ItemsSource = _currentData.DefaultView;
            lblStatus.Text = "Статистика сформирована";
        }

        private async System.Threading.Tasks.Task GenerateRoskomnadzor()
        {
            string sqlTotal = "SELECT COUNT(*) FROM \"KiryakovaPRB\".consent WHERE status = 'active'";
            long totalActive = await Entity.NumExecuteAsync(sqlTotal);

            string sqlByPurpose = @"
        SELECT p.name, COUNT(c.id) as cnt
        FROM ""KiryakovaPRB"".processing_purpose p
        LEFT JOIN ""KiryakovaPRB"".consent c ON p.id = c.purpose_id AND c.status = 'active'
        GROUP BY p.id, p.name";

            // Используем DataTable, чтобы избежать dynamic
            var dtPurpose = await Entity.GetDataTableAsync(sqlByPurpose);

            string sqlRevoked = "SELECT COUNT(*) FROM \"KiryakovaPRB\".consent WHERE status = 'revoked' AND revocation_date >= date_trunc('year', CURRENT_DATE)";
            long revokedThisYear = await Entity.NumExecuteAsync(sqlRevoked);

            string sqlCompliant = @"
        SELECT COUNT(*) FROM ""KiryakovaPRB"".consent 
                WHERE status = 'active' AND acquisition_method IN('paper', 'бумажный носитель', 'укэп', 'esign')";
            long compliant = await Entity.NumExecuteAsync(sqlCompliant);
            int percent = totalActive > 0 ? (int)((double)compliant / totalActive * 100) : 0;

            var dt = new DataTable();
            dt.Columns.Add("Показатель");
            dt.Columns.Add("Значение");
            dt.Rows.Add("Всего активных согласий", totalActive);
            dt.Rows.Add("Согласий по целям:", "");

            foreach (DataRow row in dtPurpose.Rows)
            {
                string purposeName = row["name"]?.ToString() ?? "—";
                long cnt = row["cnt"] != DBNull.Value ? Convert.ToInt64(row["cnt"]) : 0;
                dt.Rows.Add($"  - {purposeName}", cnt);
            }

            dt.Rows.Add("Отозвано за текущий год", revokedThisYear);
            dt.Rows.Add("Процент согласий с отдельным документом", $"{percent}%");

            _currentData = dt;
            dgReport.ItemsSource = _currentData.DefaultView;
            lblStatus.Text = "Отчёт для Роскомнадзора сформирован";
        }

        // ------------------ Экспорт CSV ------------------
        private void btnExport_Click(object sender, RoutedEventArgs e)
        {
            if (_currentData == null || _currentData.Rows.Count == 0)
            {
                MessageBox.Show("Нет данных для экспорта. Сначала сформируйте отчёт.", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var saveDialog = new SaveFileDialog
            {
                Filter = "CSV files (*.csv)|*.csv",
                FileName = $"{_currentReportType}_{DateTime.Now:yyyyMMdd_HHmmss}.csv"
            };
            if (saveDialog.ShowDialog() == true)
            {
                ExportDataTableToCsv(_currentData, saveDialog.FileName);
                MessageBox.Show($"Отчёт сохранён: {saveDialog.FileName}", "Экспорт", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void ExportDataTableToCsv(DataTable dt, string path)
        {
            var sb = new StringBuilder();
            sb.AppendLine(string.Join(";", dt.Columns.Cast<DataColumn>().Select(c => c.ColumnName)));
            foreach (DataRow row in dt.Rows)
            {
                var values = row.ItemArray.Select(v => v?.ToString()?.Replace(";", ",") ?? "");
                sb.AppendLine(string.Join(";", values));
            }
            System.IO.File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
        }

        // ------------------ Вспомогательные методы ------------------
        private T FindVisualChild<T>(DependencyObject parent, Func<T, bool>? predicate = null) where T : FrameworkElement
        {
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                if (child is T typed && (predicate == null || predicate(typed)))
                    return typed;
                var result = FindVisualChild<T>(child, predicate);
                if (result != null)
                    return result;
            }
            return null;
        }

        private T? FindVisualChild<T>(DependencyObject parent, int index) where T : FrameworkElement
        {
            var children = new List<T>();
            FindAllChildren(parent, children);
            return index < children.Count ? children[index] : null;
        }

        private void FindAllChildren<T>(DependencyObject parent, List<T> result) where T : FrameworkElement
        {
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                if (child is T typed)
                    result.Add(typed);
                FindAllChildren(child, result);
            }
        }

        private class SubjectSimple
        {
            public int Id { get; set; }
            public string LastName { get; set; } = "";
            public string FirstName { get; set; } = "";
            public string? MiddleName { get; set; }
        }
    }
}