using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Consent_Manager.Helpers;
using Consent_Manager.Infrastructure;
using Consent_Manager.Models;
using Microsoft.Win32;
using Npgsql;

namespace Consent_Manager.Pages
{
    public partial class RegisterConsentPage : Page
    {
        private WizardData _wizardData = new WizardData();
        private int _currentStep = 1;
        private const int TotalSteps = 6;

        private List<ProcessingPurpose> _purposes = new List<ProcessingPurpose>();
        private List<DataCategory> _allCategories = new List<DataCategory>();
        private List<DataCategory> _availableCategories = new List<DataCategory>();

        public RegisterConsentPage() : this(null) { }

        public RegisterConsentPage(DataSubject? subject)
        {
            InitializeComponent();
            _wizardData.Subject = subject;
            Loaded += RegisterConsentPage_Loaded;
            ApplyPermissions();
        }

        private void ApplyPermissions()
        {
            if (!RoleHelper.CanEdit)
            {
                btnPrev.IsEnabled = false;
                btnNext.IsEnabled = false;
                btnSave.IsEnabled = false;
                lblError.Text = "У вас нет прав на регистрацию согласий";
                lblError.Visibility = Visibility.Visible;
            }
        }

        private async void RegisterConsentPage_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadReferenceData();
            _currentStep = (_wizardData.Subject != null) ? 2 : 1;
            BuildStep(_currentStep);
        }

        private async System.Threading.Tasks.Task LoadReferenceData()
        {
            try
            {
                string purposesSql = "SELECT * FROM \"KiryakovaPRB\".processing_purpose WHERE is_active = true ORDER BY name";
                _purposes = await System.Threading.Tasks.Task.Run(() => Entity.Execute<ProcessingPurpose>(purposesSql));

                string categoriesSql = "SELECT * FROM \"KiryakovaPRB\".data_category ORDER BY name";
                _allCategories = await System.Threading.Tasks.Task.Run(() => Entity.Execute<DataCategory>(categoriesSql));
            }
            catch (Exception ex)
            {
                ShowError("Ошибка загрузки справочников: " + ex.Message);
            }
        }

        private void BuildStep(int step)
        {
            spStepContent.Children.Clear();
            switch (step)
            {
                case 1: BuildStep1(); break;
                case 2: BuildStep2(); break;
                case 3: BuildStep3(); break;
                case 4: BuildStep4(); break;
                case 5: BuildStep5(); break;
                case 6: BuildStep6(); break;
            }

            btnPrev.Visibility = step > 1 ? Visibility.Visible : Visibility.Collapsed;
            btnNext.Visibility = step < TotalSteps ? Visibility.Visible : Visibility.Collapsed;
            btnSave.Visibility = step == TotalSteps ? Visibility.Visible : Visibility.Collapsed;

            lblStep.Text = $"Шаг {step} из {TotalSteps}: {GetStepName(step)}";
            progressStep.Value = (step - 0.5) / TotalSteps * 100;
        }

        private string GetStepName(int step)
        {
            return step switch
            {
                1 => "Выбор субъекта",
                2 => "Выбор цели обработки",
                3 => "Выбор категорий данных",
                4 => "Срок действия",
                5 => "Подтверждение получения",
                6 => "Предпросмотр и сохранение",
                _ => ""
            };
        }

        // ========== ШАГ 1: ВЫБОР СУБЪЕКТА (исправлен) ==========
        private void BuildStep1()
        {
            var panel = new StackPanel();
            panel.Children.Add(new TextBlock { Text = "🔍 Выберите или создайте субъекта ПДн", Style = (Style)Resources["StepHeader"] });

            // Если субъект уже задан
            if (_wizardData.Subject != null)
            {
                var infoBorder = new Border
                {
                    Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E8F5E9")),
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(10),
                    Margin = new Thickness(0, 0, 0, 15)
                };
                var infoStack = new StackPanel();
                infoStack.Children.Add(new TextBlock { Text = "✅ Выбранный субъект:", FontWeight = FontWeights.Bold });
                infoStack.Children.Add(new TextBlock
                {
                    Text = $"{_wizardData.Subject.LastName} {_wizardData.Subject.FirstName} {_wizardData.Subject.MiddleName}\nТелефон: {_wizardData.Subject.Phone}\nEmail: {_wizardData.Subject.Email}",
                    TextWrapping = TextWrapping.Wrap
                });
                var btnChange = new Button { Content = "🔄 Выбрать другого субъекта", Style = (Style)Resources["ActionButton"], Margin = new Thickness(0, 10, 0, 0) };
                infoStack.Children.Add(btnChange);
                infoBorder.Child = infoStack;
                panel.Children.Add(infoBorder);

                btnChange.Click += (s, e) =>
                {
                    _wizardData.Subject = null;
                    BuildStep1();
                };
                spStepContent.Children.Add(panel);
                return;
            }

            // Форма поиска
            var searchPanel = new Grid { Margin = new Thickness(0, 0, 0, 15) };
            searchPanel.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            searchPanel.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var txtSearch = new TextBox { Height = 32, FontSize = 13, Padding = new Thickness(8, 4, 8, 4) };
            var btnSearch = new Button { Content = "🔍 Найти", Style = (Style)Resources["ActionButton"], Margin = new Thickness(5, 0, 0, 0) };
            Grid.SetColumn(txtSearch, 0);
            Grid.SetColumn(btnSearch, 1);
            searchPanel.Children.Add(txtSearch);
            searchPanel.Children.Add(btnSearch);
            panel.Children.Add(searchPanel);

            var dgSubjects = new DataGrid { Style = (Style)Resources["DataGridStyle"], MaxHeight = 250, Margin = new Thickness(0, 0, 0, 15) };
            dgSubjects.Columns.Add(new DataGridTextColumn { Header = "ID", Binding = new System.Windows.Data.Binding("Id"), Width = 50 });
            dgSubjects.Columns.Add(new DataGridTextColumn { Header = "Фамилия", Binding = new System.Windows.Data.Binding("LastName"), Width = 120 });
            dgSubjects.Columns.Add(new DataGridTextColumn { Header = "Имя", Binding = new System.Windows.Data.Binding("FirstName"), Width = 120 });
            dgSubjects.Columns.Add(new DataGridTextColumn { Header = "Телефон", Binding = new System.Windows.Data.Binding("Phone"), Width = 100 });
            dgSubjects.Columns.Add(new DataGridTextColumn { Header = "Email", Binding = new System.Windows.Data.Binding("Email"), Width = 150 });
            panel.Children.Add(dgSubjects);

            var btnNewSubject = new Button { Content = "➕ Создать нового субъекта", Style = (Style)Resources["ActionButton"], Margin = new Thickness(0, 5, 0, 10) };
            panel.Children.Add(btnNewSubject);

            var selectedBorder = new Border { Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F0F8FF")), CornerRadius = new CornerRadius(8), Padding = new Thickness(10), Margin = new Thickness(0, 10, 0, 0) };
            var selectedStack = new StackPanel();
            selectedStack.Children.Add(new TextBlock { Text = "✅ Выбранный субъект:", FontWeight = FontWeights.Bold });
            var selectedText = new TextBlock { Text = "Не выбран", TextWrapping = TextWrapping.Wrap };
            selectedStack.Children.Add(selectedText);
            selectedBorder.Child = selectedStack;
            panel.Children.Add(selectedBorder);

            spStepContent.Children.Add(panel);

            // Обработчик поиска с использованием DTO
            async void SearchClick(object s, RoutedEventArgs e)
            {
                string search = txtSearch.Text.Trim();
                if (string.IsNullOrEmpty(search))
                {
                    dgSubjects.ItemsSource = null;
                    return;
                }
                string sql = @"
                    SELECT id, last_name, first_name, middle_name, phone, email 
                    FROM ""KiryakovaPRB"".data_subject 
                    WHERE last_name ILIKE @search OR first_name ILIKE @search OR phone ILIKE @search OR email ILIKE @search
                    ORDER BY last_name, first_name";
                var param = new NpgsqlParameter("@search", $"%{search}%");
                var subjects = await System.Threading.Tasks.Task.Run(() => Entity.Execute<SubjectSearchResult>(sql, param));
                dgSubjects.ItemsSource = subjects;
            }

            btnSearch.Click += (s, e) => SearchClick(s, e);
            txtSearch.KeyDown += (s, e) => { if (e.Key == System.Windows.Input.Key.Enter) SearchClick(s, e); };

            // Выбор строки
            dgSubjects.SelectionChanged += (s, e) =>
            {
                var selected = dgSubjects.SelectedItem as SubjectSearchResult;
                if (selected != null)
                {
                    // Создаём полноценный DataSubject из результатов поиска
                    _wizardData.Subject = new DataSubject
                    {
                        Id = selected.Id,
                        LastName = selected.LastName,
                        FirstName = selected.FirstName,
                        MiddleName = selected.MiddleName,
                        Phone = selected.Phone,
                        Email = selected.Email
                    };
                    selectedText.Text = $"{selected.LastName} {selected.FirstName} {selected.MiddleName}\nТелефон: {selected.Phone}\nEmail: {selected.Email}";
                    selectedText.Foreground = Brushes.Green;
                }
            };

            btnNewSubject.Click += async (s, e) =>
            {
                var cardPage = new DataSubjectCardPage(null, false);
                cardPage.DataChanged += async (sender, args) =>
                {
                    await LoadLastSubject();
                    BuildStep1();
                };
                NavigationService?.Navigate(cardPage);
            };
        }

        private async System.Threading.Tasks.Task LoadLastSubject()
        {
            string sql = "SELECT id, last_name, first_name, middle_name, phone, email FROM \"KiryakovaPRB\".data_subject ORDER BY id DESC LIMIT 1";
            var last = await System.Threading.Tasks.Task.Run(() => Entity.Execute<SubjectSearchResult>(sql));
            if (last.Any())
            {
                var s = last.First();
                _wizardData.Subject = new DataSubject
                {
                    Id = s.Id,
                    LastName = s.LastName,
                    FirstName = s.FirstName,
                    MiddleName = s.MiddleName,
                    Phone = s.Phone,
                    Email = s.Email
                };
            }
        }

        // ========== ШАГ 2: ВЫБОР ЦЕЛИ ==========
        private void BuildStep2()
        {
            var panel = new StackPanel();
            panel.Children.Add(new TextBlock { Text = "🎯 Выберите цель обработки персональных данных", Style = (Style)Resources["StepHeader"] });

            var listBox = new ListBox { Height = 250, DisplayMemberPath = "Name", SelectedValuePath = "Id" };
            listBox.ItemsSource = _purposes;
            panel.Children.Add(listBox);

            var infoText = new TextBlock { Style = (Style)Resources["InfoText"] };
            panel.Children.Add(infoText);

            spStepContent.Children.Add(panel);

            listBox.SelectionChanged += (s, e) =>
            {
                if (listBox.SelectedItem is ProcessingPurpose purpose)
                {
                    _wizardData.Purpose = purpose;
                    infoText.Text = $"Правовое основание: {purpose.LegalBasis}\nСрок хранения по умолчанию: {purpose.DefaultRetentionDays ?? 0} дней";
                    infoText.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#2C3E50"));
                }
                else
                {
                    _wizardData.Purpose = null;
                    infoText.Text = "";
                }
            };
        }

        // ========== ШАГ 3: ВЫБОР КАТЕГОРИЙ (исправлен: дожидаемся загрузки) ==========
        private async void BuildStep3()
        {
            if (_wizardData.Purpose == null)
            {
                ShowError("Сначала выберите цель обработки на шаге 2");
                btnNext_Click(null, null);
                return;
            }

            // Показать индикатор загрузки
            var loadingText = new TextBlock { Text = "Загрузка категорий данных...", FontSize = 14, Foreground = Brushes.Gray };
            spStepContent.Children.Clear();
            spStepContent.Children.Add(loadingText);

            // Загружаем категории
            await LoadAvailableCategoriesAsync();

            var panel = new StackPanel();
            panel.Children.Add(new TextBlock { Text = "📋 Выберите категории данных, на обработку которых даётся согласие", Style = (Style)Resources["StepHeader"] });

            if (_availableCategories == null || !_availableCategories.Any())
            {
                panel.Children.Add(new TextBlock
                {
                    Text = "⚠️ Для выбранной цели не заданы категории данных. Обратитесь к администратору.",
                    FontSize = 13,
                    Foreground = Brushes.Red,
                    Margin = new Thickness(0, 10, 0, 10)
                });
            }
            else
            {
                var checkList = new ListBox { SelectionMode = SelectionMode.Multiple, Height = 300 };
                checkList.DisplayMemberPath = "Name";
                checkList.ItemsSource = _availableCategories;
                panel.Children.Add(checkList);

                panel.Children.Add(new TextBlock
                {
                    Text = "Согласно ФЗ-152, согласие должно быть конкретным по перечню данных",
                    Style = (Style)Resources["InfoText"],
                    Foreground = Brushes.Gray
                });

                checkList.SelectionChanged += (s, e) =>
                {
                    _wizardData.SelectedCategories = checkList.SelectedItems.Cast<DataCategory>().ToList();
                };
            }

            spStepContent.Children.Clear();
            spStepContent.Children.Add(panel);
        }

        // Асинхронная загрузка категорий для текущей цели
        private async System.Threading.Tasks.Task LoadAvailableCategoriesAsync()
        {
            if (_wizardData.Purpose == null) return;
            try
            {
                string sql = @"
            SELECT c.* 
            FROM ""KiryakovaPRB"".data_category c
            JOIN ""KiryakovaPRB"".purpose_data_category pdc ON c.id = pdc.category_id
            WHERE pdc.purpose_id = @purposeId
            ORDER BY c.name";
                var param = new NpgsqlParameter("@purposeId", _wizardData.Purpose.Id);
                _availableCategories = await System.Threading.Tasks.Task.Run(() => Entity.Execute<DataCategory>(sql, param));
            }
            catch (Exception ex)
            {
                ShowError("Ошибка загрузки категорий: " + ex.Message);
                _availableCategories = new List<DataCategory>();
            }
        }

        // ========== ШАГ 4: СРОК ДЕЙСТВИЯ ==========
        private void BuildStep4()
        {
            var panel = new StackPanel();
            panel.Children.Add(new TextBlock { Text = "⏱ Укажите срок действия согласия", Style = (Style)Resources["StepHeader"] });

            var rbIndefinite = new RadioButton { Content = "Бессрочно", IsChecked = true, Margin = new Thickness(0, 5, 0, 5) };
            var rbLimited = new RadioButton { Content = "На определённый срок", Margin = new Thickness(0, 5, 0, 5) };
            var dpExpiration = new DatePicker { IsEnabled = false, Width = 200, Margin = new Thickness(25, 5, 0, 10) };

            rbLimited.Checked += (s, e) => dpExpiration.IsEnabled = true;
            rbIndefinite.Checked += (s, e) => dpExpiration.IsEnabled = false;

            panel.Children.Add(rbIndefinite);
            panel.Children.Add(rbLimited);
            panel.Children.Add(dpExpiration);

            if (_wizardData.Purpose?.DefaultRetentionDays > 0)
            {
                var defaultDate = DateTime.Now.AddDays(_wizardData.Purpose.DefaultRetentionDays.Value);
                panel.Children.Add(new TextBlock { Text = $"Рекомендуемый срок по умолчанию: {defaultDate:dd.MM.yyyy}", FontSize = 11, Foreground = Brushes.Gray });
            }

            spStepContent.Children.Add(panel);

            void UpdateData()
            {
                _wizardData.IsIndefinite = rbIndefinite.IsChecked == true;
                _wizardData.ExpirationDate = rbLimited.IsChecked == true ? DateOnly.FromDateTime(dpExpiration.SelectedDate ?? DateTime.Now.AddYears(1)) : null;
            }
            rbIndefinite.Checked += (s, e) => UpdateData();
            rbLimited.Checked += (s, e) => UpdateData();
            dpExpiration.SelectedDateChanged += (s, e) => UpdateData();
        }

        // ========== ШАГ 5: ПОДТВЕРЖДЕНИЕ ПОЛУЧЕНИЯ ==========
        private void BuildStep5()
        {
            var panel = new StackPanel();
            panel.Children.Add(new TextBlock { Text = "📄 Подтверждение получения согласия", Style = (Style)Resources["StepHeader"] });

            var cmbMethod = new ComboBox { Height = 32, Margin = new Thickness(0, 10, 0, 10) };
            cmbMethod.Items.Add(new ComboBoxItem { Content = "Бумажный носитель", Tag = "paper" });
            cmbMethod.Items.Add(new ComboBoxItem { Content = "Усиленная квалифицированная электронная подпись (УКЭП)", Tag = "esign" });
            cmbMethod.Items.Add(new ComboBoxItem { Content = "Отметка на сайте", Tag = "website" });
            cmbMethod.SelectedIndex = 0;
            panel.Children.Add(cmbMethod);

            var lblFile = new TextBlock { Text = "Прикрепите скан бумажного согласия (если применимо):", Margin = new Thickness(0, 10, 0, 5) };
            panel.Children.Add(lblFile);

            var filePanel = new StackPanel { Orientation = Orientation.Horizontal };
            var txtFilePath = new TextBox { Width = 400, IsReadOnly = true, Margin = new Thickness(0, 0, 10, 0) };
            var btnBrowse = new Button { Content = "Обзор...", Style = (Style)Resources["ActionButton"] };
            filePanel.Children.Add(txtFilePath);
            filePanel.Children.Add(btnBrowse);
            panel.Children.Add(filePanel);

            spStepContent.Children.Add(panel);

            btnBrowse.Click += (s, e) =>
            {
                var dialog = new OpenFileDialog { Filter = "Image files|*.jpg;*.jpeg;*.png;*.pdf|All files|*.*" };
                if (dialog.ShowDialog() == true)
                {
                    txtFilePath.Text = dialog.FileName;
                    _wizardData.ScannedDocumentPath = dialog.FileName;
                }
            };

            cmbMethod.SelectionChanged += (s, e) =>
            {
                var selected = cmbMethod.SelectedItem as ComboBoxItem;
                _wizardData.AcquisitionMethod = selected?.Tag?.ToString() ?? "paper";
            };
        }

        // ========== ШАГ 6: ПРЕДПРОСМОТР ==========
        private void BuildStep6()
        {
            var panel = new StackPanel();
            panel.Children.Add(new TextBlock { Text = "🔍 Проверьте данные перед сохранением", Style = (Style)Resources["StepHeader"] });

            var summary = new StackPanel { Margin = new Thickness(0, 10, 0, 0) };

            AddSummaryLine(summary, "Субъект:", _wizardData.Subject != null ? $"{_wizardData.Subject.LastName} {_wizardData.Subject.FirstName}" : "Не выбран");
            AddSummaryLine(summary, "Цель обработки:", _wizardData.Purpose?.Name ?? "Не выбрана");
            AddSummaryLine(summary, "Категории данных:", _wizardData.SelectedCategories != null ? string.Join(", ", _wizardData.SelectedCategories.Select(c => c.Name)) : "Не выбраны");
            AddSummaryLine(summary, "Срок действия:", _wizardData.IsIndefinite ? "Бессрочно" : (_wizardData.ExpirationDate?.ToString("dd.MM.yyyy") ?? "Не указан"));
            AddSummaryLine(summary, "Способ получения:", _wizardData.AcquisitionMethod);
            AddSummaryLine(summary, "Файл скана:", string.IsNullOrEmpty(_wizardData.ScannedDocumentPath) ? "Не прикреплён" : System.IO.Path.GetFileName(_wizardData.ScannedDocumentPath));

            panel.Children.Add(summary);
            spStepContent.Children.Add(panel);
        }

        private void AddSummaryLine(StackPanel panel, string label, string value)
        {
            var grid = new Grid { Margin = new Thickness(0, 5, 0, 5) };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var lbl = new TextBlock { Text = label, FontWeight = FontWeights.Bold, Width = 150 };
            var val = new TextBlock { Text = value, TextWrapping = TextWrapping.Wrap };
            Grid.SetColumn(lbl, 0);
            Grid.SetColumn(val, 1);
            grid.Children.Add(lbl);
            grid.Children.Add(val);
            panel.Children.Add(grid);
        }

        // ========== НАВИГАЦИЯ ==========
        private void btnNext_Click(object sender, RoutedEventArgs e)
        {
            if (!ValidateCurrentStep()) return;
            if (_currentStep < TotalSteps)
            {
                _currentStep++;
                BuildStep(_currentStep);
            }
        }

        private void btnPrev_Click(object sender, RoutedEventArgs e)
        {
            if (_currentStep > 1)
            {
                _currentStep--;
                BuildStep(_currentStep);
            }
        }

        private bool ValidateCurrentStep()
        {
            switch (_currentStep)
            {
                case 1:
                    if (_wizardData.Subject == null)
                    {
                        ShowError("Необходимо выбрать или создать субъекта ПДн");
                        return false;
                    }
                    break;
                case 2:
                    if (_wizardData.Purpose == null)
                    {
                        ShowError("Выберите цель обработки");
                        return false;
                    }
                    break;
                case 3:
                    if (_wizardData.SelectedCategories == null || !_wizardData.SelectedCategories.Any())
                    {
                        ShowError("Выберите хотя бы одну категорию данных");
                        return false;
                    }
                    break;
                case 4:
                    if (!_wizardData.IsIndefinite && _wizardData.ExpirationDate == null)
                    {
                        ShowError("Укажите дату окончания срока или выберите 'Бессрочно'");
                        return false;
                    }
                    break;
                case 5:
                    if (string.IsNullOrEmpty(_wizardData.AcquisitionMethod))
                    {
                        ShowError("Укажите способ получения согласия");
                        return false;
                    }
                    break;
            }
            HideError();
            return true;
        }

        // ========== СОХРАНЕНИЕ ==========
        private async void btnSave_Click(object sender, RoutedEventArgs e)
        {
            if (!ValidateCurrentStep()) return;

            btnSave.IsEnabled = false;
            btnSave.Content = "Сохранение...";

            try
            {
                int? templateId = await GetCurrentTemplateId(_wizardData.Purpose.Id);

                string insertSql = @"
                    INSERT INTO ""KiryakovaPRB"".consent
                    (subject_id, purpose_id, template_id, consent_date, consent_time, acquisition_method,
                     expiration_date, is_indefinite, status, created_by, created_at)
                    VALUES (@subjectId, @purposeId, @templateId, @consentDate, @consentTime, @acquisitionMethod,
                            @expirationDate, @isIndefinite, 'active', @userId, CURRENT_TIMESTAMP)
                    RETURNING id";

                var now = DateTime.Now;
                var parameters = new[]
                {
                    new NpgsqlParameter("@subjectId", _wizardData.Subject.Id),
                    new NpgsqlParameter("@purposeId", _wizardData.Purpose.Id),
                    new NpgsqlParameter("@templateId", templateId.HasValue ? (object)templateId.Value : DBNull.Value),
                    new NpgsqlParameter("@consentDate", DateOnly.FromDateTime(now)),
                    new NpgsqlParameter("@consentTime", TimeOnly.FromDateTime(now)),
                    new NpgsqlParameter("@acquisitionMethod", _wizardData.AcquisitionMethod),
                    new NpgsqlParameter("@expirationDate", _wizardData.IsIndefinite ? DBNull.Value : (object)_wizardData.ExpirationDate.Value),
                    new NpgsqlParameter("@isIndefinite", _wizardData.IsIndefinite),
                    new NpgsqlParameter("@userId", App.CurrentUser?.Id ?? (object)DBNull.Value)
                };

                int consentId = (int)await System.Threading.Tasks.Task.Run(() => Entity.NumExecute(insertSql, parameters));

                foreach (var cat in _wizardData.SelectedCategories)
                {
                    string linkSql = "INSERT INTO \"KiryakovaPRB\".consent_data_category (consent_id, category_id) VALUES (@consentId, @catId)";
                    var linkParams = new[]
                    {
                        new NpgsqlParameter("@consentId", consentId),
                        new NpgsqlParameter("@catId", cat.Id)
                    };
                    await System.Threading.Tasks.Task.Run(() => Entity.ExecuteNonQuery(linkSql, linkParams));
                }

                if (!string.IsNullOrEmpty(_wizardData.ScannedDocumentPath) && File.Exists(_wizardData.ScannedDocumentPath))
                {
                    string targetDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Scans");
                    if (!Directory.Exists(targetDir)) Directory.CreateDirectory(targetDir);
                    string newFileName = $"{consentId}_{DateTime.Now:yyyyMMddHHmmss}{Path.GetExtension(_wizardData.ScannedDocumentPath)}";
                    string targetPath = Path.Combine(targetDir, newFileName);
                    File.Copy(_wizardData.ScannedDocumentPath, targetPath);
                    string updatePathSql = "UPDATE \"KiryakovaPRB\".consent SET scanned_document_path = @path WHERE id = @id";
                    var pathParam = new NpgsqlParameter("@path", targetPath);
                    var idParam = new NpgsqlParameter("@id", consentId);
                    await System.Threading.Tasks.Task.Run(() => Entity.ExecuteNonQuery(updatePathSql, pathParam, idParam));
                }

                string auditSql = @"
                    INSERT INTO ""KiryakovaPRB"".audit_log
                    (consent_id, subject_id, event_type, event_timestamp, user_id, old_value_json, new_value_json, comment)
                    VALUES (@consentId, @subjectId, 'CREATE', CURRENT_TIMESTAMP, @userId, NULL, @newJson, @comment)";
                var newJson = System.Text.Json.JsonSerializer.Serialize(new { consentId, purpose = _wizardData.Purpose.Name, categories = _wizardData.SelectedCategories.Select(c => c.Name) });
                var auditParams = new[]
                {
                    new NpgsqlParameter("@consentId", consentId),
                    new NpgsqlParameter("@subjectId", _wizardData.Subject.Id),
                    new NpgsqlParameter("@userId", App.CurrentUser?.Id ?? (object)DBNull.Value),
                    new NpgsqlParameter("@newJson", newJson),
                    new NpgsqlParameter("@comment", $"Согласие зарегистрировано оператором {App.CurrentUser?.FullName}")
                };
                await System.Threading.Tasks.Task.Run(() => Entity.ExecuteNonQuery(auditSql, auditParams));

                MessageBox.Show($"Согласие успешно зарегистрировано!\nНомер записи: {consentId}", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                NavigationService?.GoBack();
            }
            catch (Exception ex)
            {
                ShowError("Ошибка сохранения: " + ex.Message);
            }
            finally
            {
                btnSave.IsEnabled = true;
                btnSave.Content = "✅ Зарегистрировать";
            }
        }

        private async System.Threading.Tasks.Task<int?> GetCurrentTemplateId(int purposeId)
        {
            string sql = "SELECT id FROM \"KiryakovaPRB\".consent_template WHERE purpose_id = @purposeId AND is_current = true";
            var param = new NpgsqlParameter("@purposeId", purposeId);
            var result = await System.Threading.Tasks.Task.Run(() => Entity.Execute<ConsentTemplate>(sql, param));
            return result.FirstOrDefault()?.Id;
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            NavigationService?.GoBack();
        }

        private void ShowError(string msg)
        {
            lblError.Text = msg;
            lblError.Visibility = Visibility.Visible;
        }

        private void HideError()
        {
            lblError.Visibility = Visibility.Collapsed;
        }

        // ========== DTO для поиска субъектов (только нужные поля) ==========
        private class SubjectSearchResult
        {
            public int Id { get; set; }
            public string LastName { get; set; } = string.Empty;
            public string FirstName { get; set; } = string.Empty;
            public string? MiddleName { get; set; }
            public string? Phone { get; set; }
            public string? Email { get; set; }
        }
    }

    // Класс для хранения данных мастера (оставлен без изменений)
    public class WizardData
    {
        public DataSubject? Subject { get; set; }
        public ProcessingPurpose? Purpose { get; set; }
        public List<DataCategory> SelectedCategories { get; set; } = new List<DataCategory>();
        public bool IsIndefinite { get; set; } = true;
        public DateOnly? ExpirationDate { get; set; }
        public string AcquisitionMethod { get; set; } = "paper";
        public string? ScannedDocumentPath { get; set; }
    }
}