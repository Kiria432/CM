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
    public partial class DataSubjectCardPage : Page
    {
        private DataSubject? _subject;
        private bool _isReadOnly;
        private bool _isNewSubject;

        public event EventHandler? DataChanged;

        public DataSubjectCardPage(DataSubject? subject = null) : this(subject, false)
        {
        }

        public DataSubjectCardPage(DataSubject? subject = null, bool readOnly = false)
        {
            InitializeComponent();
            _subject = subject;
            _isReadOnly = readOnly || RoleHelper.IsAuditor;  // Auditor всегда в режиме чтения
            _isNewSubject = subject == null;

            InitializeUI();
            ApplyPermissions();
        }

        private void ApplyPermissions()
        {
            // Если режим только чтения - скрываем кнопки редактирования
            if (_isReadOnly || RoleHelper.IsAuditor)
            {
                btnSave.Visibility = Visibility.Collapsed;
                btnRegisterConsent.Visibility = Visibility.Collapsed;
                MakeReadOnly();
            }
            // Оператор и Админ могут редактировать и создавать согласия
            else if (RoleHelper.CanEdit)
            {
                btnSave.Visibility = Visibility.Visible;
                btnRegisterConsent.Visibility = !_isNewSubject ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        private void InitializeUI()
        {
            if (_isNewSubject)
            {
                lblTitle.Text = "➕ Новый субъект персональных данных";
                btnRegisterConsent.Visibility = Visibility.Collapsed;
            }
            else
            {
                lblTitle.Text = $"👤 Карточка субъекта: {_subject?.LastName} {_subject?.FirstName}";
                LoadSubjectData();

                if (_isReadOnly)
                {
                    MakeReadOnly();
                    btnSave.Visibility = Visibility.Collapsed;
                    btnRegisterConsent.Visibility = Visibility.Collapsed;
                }
            }

            LoadConsents();
        }

        private void LoadSubjectData()
        {
            if (_subject == null) return;

            txtLastName.Text = _subject.LastName;
            txtFirstName.Text = _subject.FirstName;
            txtMiddleName.Text = _subject.MiddleName;
            txtPhone.Text = _subject.Phone;
            txtEmail.Text = _subject.Email;
            txtPassportSeries.Text = _subject.PassportSeries;
            txtPassportNumber.Text = _subject.PassportNumber;
            txtPassportIssuedBy.Text = _subject.PassportIssuedBy;
            txtRegistrationAddress.Text = _subject.RegistrationAddress;

            if (_subject.BirthDate.HasValue)
                dpBirthDate.SelectedDate = _subject.BirthDate.Value;

            if (_subject.PassportIssueDate.HasValue)
                dpPassportIssueDate.SelectedDate = _subject.PassportIssueDate.Value;
        }

        private void MakeReadOnly()
        {
            txtLastName.IsReadOnly = true;
            txtFirstName.IsReadOnly = true;
            txtMiddleName.IsReadOnly = true;
            txtPhone.IsReadOnly = true;
            txtEmail.IsReadOnly = true;
            txtPassportSeries.IsReadOnly = true;
            txtPassportNumber.IsReadOnly = true;
            txtPassportIssuedBy.IsReadOnly = true;
            txtRegistrationAddress.IsReadOnly = true;
            dpBirthDate.IsEnabled = false;
            dpPassportIssueDate.IsEnabled = false;
        }

        private async void LoadConsents()
        {
            if (_subject == null) return;

            try
            {
                string sql = @"
                    SELECT c.id, c.consent_date, c.status, c.expiration_date, c.revocation_date,
                           p.name as purpose_name, c.acquisition_method
                    FROM ""KiryakovaPRB"".consent c
                    JOIN ""KiryakovaPRB"".processing_purpose p ON c.purpose_id = p.id
                    WHERE c.subject_id = @subjectId
                    ORDER BY c.created_at DESC";

                var parameter = new NpgsqlParameter("@subjectId", _subject.Id);
                var consents = await System.Threading.Tasks.Task.Run(() =>
                    Entity.Execute<ConsentInfo>(sql, parameter));

                var active = consents.Where(c => c.Status == "active").ToList();
                if (active.Any())
                {
                    icActiveConsents.ItemsSource = active;
                    lblNoActive.Visibility = Visibility.Collapsed;
                }
                else
                {
                    lblNoActive.Visibility = Visibility.Visible;
                }

                dgConsentHistory.ItemsSource = consents;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading consents: {ex.Message}");
            }
        }

        private async void btnSave_Click(object sender, RoutedEventArgs e)
        {
            // Проверка прав
            if (!RoleHelper.CanEdit)
            {
                MessageBox.Show("У вас нет прав на редактирование", "Доступ запрещён",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!ValidateFields()) return;

            try
            {
                if (_isNewSubject)
                {
                    await InsertSubject();
                }
                else
                {
                    await UpdateSubject();
                }

                DataChanged?.Invoke(this, EventArgs.Empty);
                NavigationService?.GoBack();
            }
            catch (Exception ex)
            {
                ShowError(ex.Message);
            }
        }

        private bool ValidateFields()
        {
            if (string.IsNullOrWhiteSpace(txtLastName.Text))
            {
                ShowError("Введите фамилию");
                return false;
            }

            if (string.IsNullOrWhiteSpace(txtFirstName.Text))
            {
                ShowError("Введите имя");
                return false;
            }

            HideError();
            return true;
        }

        private async System.Threading.Tasks.Task InsertSubject()
        {
            string sql = @"
                INSERT INTO ""KiryakovaPRB"".data_subject 
                (last_name, first_name, middle_name, birth_date, phone, email,
                 passport_series, passport_number, passport_issued_by, passport_issue_date,
                 registration_address, created_at)
                VALUES (@last_name, @first_name, @middle_name, @birth_date, @phone, @email,
                        @passport_series, @passport_number, @passport_issued_by, @passport_issue_date,
                        @registration_address, CURRENT_TIMESTAMP)";

            var parameters = GetParametersFromForm();
            int result = await System.Threading.Tasks.Task.Run(() =>
                Entity.ExecuteNonQuery(sql, parameters));

            if (result > 0)
            {
                MessageBox.Show("Субъект успешно добавлен", "Успех",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private async System.Threading.Tasks.Task UpdateSubject()
        {
            if (_subject == null) return;

            string sql = @"
                UPDATE ""KiryakovaPRB"".data_subject SET
                    last_name = @last_name,
                    first_name = @first_name,
                    middle_name = @middle_name,
                    birth_date = @birth_date,
                    phone = @phone,
                    email = @email,
                    passport_series = @passport_series,
                    passport_number = @passport_number,
                    passport_issued_by = @passport_issued_by,
                    passport_issue_date = @passport_issue_date,
                    registration_address = @registration_address,
                    updated_at = CURRENT_TIMESTAMP
                WHERE id = @id";

            var parameters = GetParametersFromForm();
            var paramList = parameters.ToList();
            paramList.Add(new NpgsqlParameter("@id", _subject.Id));

            int result = await System.Threading.Tasks.Task.Run(() =>
                Entity.ExecuteNonQuery(sql, paramList.ToArray()));

            if (result > 0)
            {
                MessageBox.Show("Данные обновлены", "Успех",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private NpgsqlParameter[] GetParametersFromForm()
        {
            return new[]
            {
                new NpgsqlParameter("@last_name", txtLastName.Text),
                new NpgsqlParameter("@first_name", txtFirstName.Text),
                new NpgsqlParameter("@middle_name", string.IsNullOrWhiteSpace(txtMiddleName.Text) ? DBNull.Value : (object)txtMiddleName.Text),
                new NpgsqlParameter("@birth_date", dpBirthDate.SelectedDate ?? (object)DBNull.Value),
                new NpgsqlParameter("@phone", string.IsNullOrWhiteSpace(txtPhone.Text) ? DBNull.Value : (object)txtPhone.Text),
                new NpgsqlParameter("@email", string.IsNullOrWhiteSpace(txtEmail.Text) ? DBNull.Value : (object)txtEmail.Text),
                new NpgsqlParameter("@passport_series", string.IsNullOrWhiteSpace(txtPassportSeries.Text) ? DBNull.Value : (object)txtPassportSeries.Text),
                new NpgsqlParameter("@passport_number", string.IsNullOrWhiteSpace(txtPassportNumber.Text) ? DBNull.Value : (object)txtPassportNumber.Text),
                new NpgsqlParameter("@passport_issued_by", string.IsNullOrWhiteSpace(txtPassportIssuedBy.Text) ? DBNull.Value : (object)txtPassportIssuedBy.Text),
                new NpgsqlParameter("@passport_issue_date", dpPassportIssueDate.SelectedDate ?? (object)DBNull.Value),
                new NpgsqlParameter("@registration_address", string.IsNullOrWhiteSpace(txtRegistrationAddress.Text) ? DBNull.Value : (object)txtRegistrationAddress.Text)
            };
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            NavigationService?.GoBack();
        }

        private void btnRegisterConsent_Click(object sender, RoutedEventArgs e)
        {
            // Проверка прав: только Admin и Operator могут регистрировать согласия
            if (!RoleHelper.CanEdit)
            {
                MessageBox.Show("У вас нет прав на регистрацию согласий", "Доступ запрещён",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (_subject != null)
            {
                var registerPage = new RegisterConsentPage(_subject);
                NavigationService?.Navigate(registerPage);
            }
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

        private class ConsentInfo
        {
            public int Id { get; set; }
            public DateTime ConsentDate { get; set; }
            public string Status { get; set; } = string.Empty;
            public DateTime? ExpirationDate { get; set; }
            public DateTime? RevocationDate { get; set; }
            public string PurposeName { get; set; } = string.Empty;
            public string AcquisitionMethod { get; set; } = string.Empty;
        }
    }
}