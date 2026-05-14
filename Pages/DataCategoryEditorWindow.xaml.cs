using System;
using System.Windows;
using Consent_Manager.Infrastructure;
using Consent_Manager.Models;
using Npgsql;

namespace Consent_Manager.Pages
{
    public partial class DataCategoryEditorWindow : Window
    {
        private DataCategory? _category;
        private bool _isNew;

        public DataCategoryEditorWindow(DataCategory? category)
        {
            InitializeComponent();
            _category = category;
            _isNew = category == null;
            LoadCategoryData();
        }

        private void LoadCategoryData()
        {
            if (_category != null)
            {
                txtName.Text = _category.Name;
                txtDescription.Text = _category.Description;
                Title = "Редактирование категории данных";
            }
            else
            {
                Title = "Новая категория данных";
            }
        }

        private async void btnSave_Click(object sender, RoutedEventArgs e)
        {
            string name = txtName.Text.Trim();
            string description = txtDescription.Text.Trim();

            if (string.IsNullOrWhiteSpace(name))
            {
                ShowError("Введите наименование категории");
                return;
            }

            btnSave.IsEnabled = false;
            btnSave.Content = "Сохранение...";

            try
            {
                if (_isNew)
                {
                    string insertSql = @"
                        INSERT INTO ""KiryakovaPRB"".data_category (name, description)
                        VALUES (@name, @description)";
                    var parameters = new[]
                    {
                        new NpgsqlParameter("@name", name),
                        new NpgsqlParameter("@description", string.IsNullOrEmpty(description) ? DBNull.Value : (object)description)
                    };
                    int rows = await Entity.ExecuteNonQueryAsync(insertSql, parameters);
                    if (rows > 0)
                    {
                        DialogResult = true;
                        Close();
                    }
                    else
                    {
                        ShowError("Ошибка при добавлении категории");
                    }
                }
                else
                {
                    string updateSql = @"
                        UPDATE ""KiryakovaPRB"".data_category 
                        SET name = @name, description = @description
                        WHERE id = @id";
                    var parameters = new[]
                    {
                        new NpgsqlParameter("@id", _category!.Id),
                        new NpgsqlParameter("@name", name),
                        new NpgsqlParameter("@description", string.IsNullOrEmpty(description) ? DBNull.Value : (object)description)
                    };
                    int rows = await Entity.ExecuteNonQueryAsync(updateSql, parameters);
                    if (rows > 0)
                    {
                        DialogResult = true;
                        Close();
                    }
                    else
                    {
                        ShowError("Ошибка при обновлении категории");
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