using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Consent_Manager.Infrastructure;
using Consent_Manager.Models;
using Npgsql;

namespace Consent_Manager.Pages
{
    public partial class DashboardPage : Page
    {
        public DashboardPage()
        {
            InitializeComponent();
            Loaded += DashboardPage_Loaded;
        }

        private async void DashboardPage_Loaded(object sender, RoutedEventArgs e)
        {
            // Устанавливаем приветствие с именем пользователя
            if (App.CurrentUser != null)
            {
                string timeOfDay = GetTimeOfDayGreeting();
                string firstName = App.CurrentUser.FullName.Split(' ')[0];
                lblGreeting.Text = $"{timeOfDay}, {firstName}!";
            }

            await LoadDashboardData();
        }

        private string GetTimeOfDayGreeting()
        {
            int hour = DateTime.Now.Hour;
            if (hour < 12) return "Доброе утро";
            if (hour < 18) return "Добрый день";
            return "Добрый вечер";
        }

        private async System.Threading.Tasks.Task LoadDashboardData()
        {
            try
            {
                // Загружаем все данные параллельно
                await System.Threading.Tasks.Task.WhenAll(
                    LoadTotalSubjects(),
                    LoadActiveConsents(),
                    LoadExpiringSoon(),
                    LoadRevokedThisMonth(),
                    LoadPurposesDistribution(),
                    LoadComplianceIndicator(),
                    LoadRecentNotifications(),
                    LoadRecentAuditEntries(),
                    LoadChartData()
                );
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async System.Threading.Tasks.Task LoadTotalSubjects()
        {
            try
            {
                string sql = "SELECT COUNT(*) FROM \"KiryakovaPRB\".data_subject";
                long count = await Entity.NumExecuteAsync(sql);
                lblTotalSubjects.Content = count.ToString();
            }
            catch (Exception ex)
            {
                lblTotalSubjects.Content = "?";
                System.Diagnostics.Debug.WriteLine($"Error loading total subjects: {ex.Message}");
            }
        }

        private async System.Threading.Tasks.Task LoadActiveConsents()
        {
            try
            {
                string sql = "SELECT COUNT(*) FROM \"KiryakovaPRB\".consent WHERE status = 'active'";
                long count = await Entity.NumExecuteAsync(sql);
                lblActiveConsents.Content = count.ToString();
            }
            catch (Exception ex)
            {
                lblActiveConsents.Content = "?";
                System.Diagnostics.Debug.WriteLine($"Error loading active consents: {ex.Message}");
            }
        }

        private async System.Threading.Tasks.Task LoadExpiringSoon()
        {
            try
            {
                string sql = @"
                    SELECT COUNT(*) 
                    FROM ""KiryakovaPRB"".consent 
                    WHERE status = 'active' 
                      AND is_indefinite = false
                      AND expiration_date IS NOT NULL 
                      AND expiration_date >= CURRENT_DATE 
                      AND expiration_date <= CURRENT_DATE + INTERVAL '30 days'";
                long count = await Entity.NumExecuteAsync(sql);
                lblExpiringSoon.Content = count.ToString();

                // Если есть истекающие согласия, меняем цвет на оранжевый
                if (count > 0)
                {
                    lblExpiringSoon.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E67E22"));
                }
                else
                {
                    lblExpiringSoon.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#1A3A6B"));
                }
            }
            catch (Exception ex)
            {
                lblExpiringSoon.Content = "?";
                System.Diagnostics.Debug.WriteLine($"Error loading expiring: {ex.Message}");
            }
        }

        private async System.Threading.Tasks.Task LoadRevokedThisMonth()
        {
            try
            {
                string sql = @"
                    SELECT COUNT(*) 
                    FROM ""KiryakovaPRB"".consent 
                    WHERE status = 'revoked' 
                      AND revocation_date >= DATE_TRUNC('month', CURRENT_DATE)::date";
                long count = await Entity.NumExecuteAsync(sql);
                lblRevokedThisMonth.Content = count.ToString();
            }
            catch (Exception ex)
            {
                lblRevokedThisMonth.Content = "?";
                System.Diagnostics.Debug.WriteLine($"Error loading revoked: {ex.Message}");
            }
        }

        private async System.Threading.Tasks.Task LoadPurposesDistribution()
        {
            try
            {
                string sql = @"
                    SELECT p.name, COUNT(c.id) as count
                    FROM ""KiryakovaPRB"".processing_purpose p
                    LEFT JOIN ""KiryakovaPRB"".consent c ON p.id = c.purpose_id AND c.status = 'active'
                    WHERE p.is_active = true
                    GROUP BY p.id, p.name
                    ORDER BY count DESC";

                var purposes = await Entity.ExecuteAsync<PurposeCount>(sql);

                long maxCount = purposes.Any() ? purposes.Max(p => p.Count) : 1;
                if (maxCount == 0) maxCount = 1;

                var purposeItems = purposes.Select(p => new
                {
                    Name = p.Name.Length > 25 ? p.Name.Substring(0, 25) + "..." : p.Name,
                    Count = p.Count,
                    MaxCount = maxCount
                }).ToList();

                icPurposesList.ItemsSource = purposeItems;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading purposes: {ex.Message}");
                icPurposesList.ItemsSource = new List<object>();
            }
        }

        private async System.Threading.Tasks.Task LoadComplianceIndicator()
        {
            try
            {
                string sql = @"
                    SELECT 
                        COUNT(*) as Total,
                        SUM(CASE 
                            WHEN acquisition_method IN ('бумажный носитель', 'укэп', 'paper', 'esign', 'digital') 
                            THEN 1 ELSE 0 
                        END) as Compliant
                    FROM ""KiryakovaPRB"".consent
                    WHERE status = 'active'";

                var result = await Entity.ExecuteAsync<ComplianceData>(sql);

                if (result.Any())
                {
                    var data = result.First();
                    int percent = data.Total > 0 ? (int)((double)data.Compliant / data.Total * 100) : 0;

                    pbCompliance.Value = percent;
                    lblComplianceScore.Text = $"{percent}%";

                    if (percent >= 90)
                    {
                        lblComplianceStatus.Text = "Отлично!";
                        lblComplianceScore.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#27AE60"));
                    }
                    else if (percent >= 70)
                    {
                        lblComplianceStatus.Text = "Хорошо";
                        lblComplianceScore.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F39C12"));
                    }
                    else
                    {
                        lblComplianceStatus.Text = "Требуется внимание";
                        lblComplianceScore.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E74C3C"));
                    }
                }
                else
                {
                    pbCompliance.Value = 0;
                    lblComplianceScore.Text = "0%";
                    lblComplianceStatus.Text = "Нет активных согласий";
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading compliance: {ex.Message}");
                pbCompliance.Value = 0;
                lblComplianceScore.Text = "Н/Д";
            }
        }

        private async System.Threading.Tasks.Task LoadRecentNotifications()
        {
            try
            {
                string sql = @"
                    SELECT 
                        n.id,
                        n.notification_date, 
                        n.notification_type,
                        n.is_sent,
                        s.last_name, 
                        s.first_name,
                        s.middle_name
                    FROM ""KiryakovaPRB"".notification n
                    LEFT JOIN ""KiryakovaPRB"".consent c ON n.consent_id = c.id
                    LEFT JOIN ""KiryakovaPRB"".data_subject s ON c.subject_id = s.id
                    WHERE n.is_sent = false
                    ORDER BY n.notification_date ASC
                    LIMIT 5";

                var notifications = await Entity.ExecuteAsync<NotificationWithSubject>(sql);

                if (notifications.Any())
                {
                    var items = notifications.Select(n => new NotificationItem
                    {
                        Icon = n.NotificationType == "expiring_soon" ? "⚠️" : n.NotificationType == "expired" ? "❌" : "🔔",
                        Title = GetNotificationTitle(n.NotificationType),
                        Message = $"{GetShortName(n)} — {FormatNotificationDate(n.NotificationDate)}",
                        DateStr = GetRelativeDate(n.NotificationDate)
                    }).ToList();

                    icNotifications.ItemsSource = items;
                    icNotifications.Visibility = Visibility.Visible;
                    lblNoNotifications.Visibility = Visibility.Collapsed;
                }
                else
                {
                    icNotifications.Visibility = Visibility.Collapsed;
                    lblNoNotifications.Visibility = Visibility.Visible;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading notifications: {ex.Message}");
                icNotifications.Visibility = Visibility.Collapsed;
                lblNoNotifications.Visibility = Visibility.Visible;
            }
        }

        private string GetNotificationTitle(string? notificationType)
        {
            return notificationType switch
            {
                "expiring_soon" => "Срок истекает",
                "expired" => "Срок истёк",
                _ => "Уведомление"
            };
        }

        private string GetShortName(NotificationWithSubject n)
        {
            string lastName = n.LastName ?? "";
            string firstName = n.FirstName != null && n.FirstName.Length > 0 ? n.FirstName[0] + "." : "";
            return $"{lastName} {firstName}".Trim();
        }

        private async System.Threading.Tasks.Task LoadRecentAuditEntries()
        {
            try
            {
                string sql = @"
                    SELECT 
                        a.id,
                        a.event_timestamp, 
                        a.event_type, 
                        a.comment,
                        a.old_value_json,
                        a.new_value_json,
                        u.full_name as user_name, 
                        s.last_name, 
                        s.first_name,
                        s.middle_name
                    FROM ""KiryakovaPRB"".audit_log a
                    LEFT JOIN ""KiryakovaPRB"".users u ON a.user_id = u.id
                    LEFT JOIN ""KiryakovaPRB"".data_subject s ON a.subject_id = s.id
                    ORDER BY a.event_timestamp DESC
                    LIMIT 10";

                var entries = await Entity.ExecuteAsync<AuditEntry>(sql);

                if (entries.Any())
                {
                    var items = entries.Select(e => new
                    {
                        Date = e.EventTimestamp.ToString("dd.MM.yyyy HH:mm"),
                        EventType = GetEventTypeDisplay(e.EventType),
                        SubjectName = e.GetSubjectFullName() ?? "—",
                        Description = GetEventDescription(e),
                        UserName = e.UserName ?? "Система"
                    }).ToList();

                    dgRecentAudit.ItemsSource = items;
                    dgRecentAudit.Visibility = Visibility.Visible;
                    lblNoAudit.Visibility = Visibility.Collapsed;
                }
                else
                {
                    dgRecentAudit.Visibility = Visibility.Collapsed;
                    lblNoAudit.Visibility = Visibility.Visible;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading audit: {ex.Message}");
                dgRecentAudit.Visibility = Visibility.Collapsed;
                lblNoAudit.Visibility = Visibility.Visible;
            }
        }

        private string GetEventDescription(AuditEntry entry)
        {
            if (!string.IsNullOrEmpty(entry.Comment))
                return entry.Comment.Length > 50 ? entry.Comment.Substring(0, 50) + "..." : entry.Comment;

            return entry.EventType?.ToUpper() switch
            {
                "CREATE" => "Создана запись согласия",
                "UPDATE" => "Обновлена запись согласия",
                "REVOKE" => "Согласие отозвано",
                "EXPIRE" => "Срок действия истёк",
                "DESTROY" => "Согласие уничтожено",
                _ => "Изменение в системе"
            };
        }

        private async System.Threading.Tasks.Task LoadChartData()
        {
            try
            {
                string sql = @"
                    SELECT 
                        DATE_TRUNC('month', consent_date::timestamp) as Month,
                        COUNT(*) as Count
                    FROM ""KiryakovaPRB"".consent
                    WHERE consent_date >= DATE_TRUNC('year', CURRENT_DATE)::date
                    GROUP BY DATE_TRUNC('month', consent_date::timestamp)
                    ORDER BY Month";

                var data = await Entity.ExecuteAsync<ChartData>(sql);

                spChart.Children.Clear();

                if (data.Any())
                {
                    int maxCount = data.Max(d => d.Count);
                    if (maxCount < 1) maxCount = 1;
                    int barWidth = 45;

                    var chartPanel = new StackPanel
                    {
                        Orientation = Orientation.Horizontal,
                        HorizontalAlignment = HorizontalAlignment.Center
                    };

                    foreach (var item in data)
                    {
                        var barStack = new StackPanel
                        {
                            Margin = new Thickness(5, 0, 5, 0),
                            HorizontalAlignment = HorizontalAlignment.Center,
                            Width = barWidth
                        };

                        int height = (item.Count * 120 / maxCount);
                        if (height < 20 && item.Count > 0) height = 20;

                        var bar = new Border
                        {
                            Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#29ABE2")),
                            CornerRadius = new CornerRadius(6, 6, 0, 0),
                            Height = height,
                            Width = barWidth - 10,
                            Margin = new Thickness(0, 0, 0, 5),
                            HorizontalAlignment = HorizontalAlignment.Center
                        };

                        var valueLabel = new TextBlock
                        {
                            Text = item.Count.ToString(),
                            FontSize = 10,
                            FontWeight = FontWeights.Bold,
                            Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#1A3A6B")),
                            HorizontalAlignment = HorizontalAlignment.Center
                        };

                        var monthLabel = new TextBlock
                        {
                            Text = item.Month.ToString("MMM", new System.Globalization.CultureInfo("ru-RU")),
                            FontSize = 9,
                            Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#666")),
                            HorizontalAlignment = HorizontalAlignment.Center
                        };

                        barStack.Children.Add(bar);
                        barStack.Children.Add(valueLabel);
                        barStack.Children.Add(monthLabel);
                        chartPanel.Children.Add(barStack);
                    }

                    var scrollViewer = new ScrollViewer
                    {
                        HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                        VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
                        Content = chartPanel,
                        MaxHeight = 200
                    };

                    spChart.Children.Add(scrollViewer);
                }
                else
                {
                    spChart.Children.Add(new TextBlock
                    {
                        Text = "Нет данных для отображения графика",
                        Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#999")),
                        HorizontalAlignment = HorizontalAlignment.Center,
                        Margin = new Thickness(20)
                    });
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading chart: {ex.Message}");
                spChart.Children.Clear();
                spChart.Children.Add(new TextBlock
                {
                    Text = "Ошибка загрузки графика",
                    Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E74C3C")),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(20)
                });
            }
        }

        private string GetEventTypeDisplay(string? eventType)
        {
            return eventType?.ToUpper() switch
            {
                "CREATE" => "🟢 Создание",
                "UPDATE" => "🔵 Изменение",
                "REVOKE" => "🔴 Отзыв",
                "EXPIRE" => "🟠 Истечение",
                "DESTROY" => "⚫ Уничтожение",
                _ => $"⚪ {eventType ?? "Unknown"}"
            };
        }

        private string GetRelativeDate(DateOnly date)
        {
            var daysDiff = (date.ToDateTime(TimeOnly.MinValue) - DateTime.Now).Days;
            if (daysDiff < 0) return $"просрочено на {-daysDiff} дн.";
            if (daysDiff == 0) return "сегодня";
            if (daysDiff == 1) return "завтра";
            if (daysDiff < 7) return $"через {daysDiff} дн.";
            return date.ToString("dd.MM");
        }

        private string FormatNotificationDate(DateOnly date)
        {
            var daysDiff = (date.ToDateTime(TimeOnly.MinValue) - DateTime.Now).Days;
            if (daysDiff < 0) return $"просрочено на {-daysDiff} дн.";
            if (daysDiff == 0) return "сегодня";
            if (daysDiff == 1) return "завтра";
            return date.ToString("dd.MM.yyyy");
        }

        // ================================================
        // ВСПОМОГАТЕЛЬНЫЕ КЛАССЫ ДЛЯ ДАННЫХ
        // ================================================


        private class PurposeCount
        {
            public string Name { get; set; } = string.Empty;
            public long Count { get; set; }  // Int32 -> Int64 (или long)
        }

        private class ComplianceData
        {
            public long Total { get; set; }     // Int32 -> long
            public long Compliant { get; set; }  // Int32 -> long
        }

        private class NotificationWithSubject
        {
            public int Id { get; set; }
            public DateOnly NotificationDate { get; set; }
            public string? NotificationType { get; set; }
            public bool IsSent { get; set; }
            public string? LastName { get; set; }
            public string? FirstName { get; set; }
            public string? MiddleName { get; set; }
        }

        private class NotificationItem
        {
            public string Icon { get; set; } = string.Empty;
            public string Title { get; set; } = string.Empty;
            public string Message { get; set; } = string.Empty;
            public string DateStr { get; set; } = string.Empty;
        }

        private class AuditEntry
        {
            public int Id { get; set; }
            public DateTime EventTimestamp { get; set; }
            public string? EventType { get; set; }
            public string? Comment { get; set; }
            public string? OldValueJson { get; set; }
            public string? NewValueJson { get; set; }
            public string? UserName { get; set; }
            public string? LastName { get; set; }
            public string? FirstName { get; set; }
            public string? MiddleName { get; set; }

            public string? GetSubjectFullName()
            {
                if (string.IsNullOrEmpty(LastName) && string.IsNullOrEmpty(FirstName))
                    return null;

                string parts = $"{LastName} {FirstName}";
                if (!string.IsNullOrEmpty(MiddleName))
                    parts += $" {MiddleName}";
                return parts.Trim();
            }
        }

        private class ChartData
        {
            public DateTime Month { get; set; }
            public int Count { get; set; }
        }
    }
}