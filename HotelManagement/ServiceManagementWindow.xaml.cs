using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Data;
using Npgsql;

namespace HotelManagement
{
    public partial class ServiceManagementWindow : Window
    {
        private int serviceId = 0;
        private bool isEditMode = false;

        public ServiceManagementWindow(int serviceId = 0)
        {
            InitializeComponent();
            this.serviceId = serviceId;
            isEditMode = serviceId > 0;

            if (isEditMode)
            {
                txtTitle.Text = "Редактирование услуги";
                LoadServiceData();
            }
        }

        private void LoadServiceData()
        {
            try
            {
                string query = "SELECT * FROM Service WHERE ID_Service_int = @serviceId";
                DataTable serviceData = DBConnection.ExecuteQuery(query,
                    new NpgsqlParameter("@serviceId", serviceId));

                if (serviceData.Rows.Count > 0)
                {
                    DataRow row = serviceData.Rows[0];

                    txtServiceName.Text = row["Service_name_str"].ToString();
                    txtPrice.Text = row["Service_price_int"].ToString();
                    // Примечание: описание может быть в другом поле
                    // В реальной базе данных нужно добавить поле Description
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void NumberValidationTextBox(object sender, TextCompositionEventArgs e)
        {
            foreach (char c in e.Text)
            {
                if (!char.IsDigit(c) && c != '.' && c != ',')
                {
                    e.Handled = true;
                    return;
                }
            }
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
            this.Close();
        }

        private void btnSave_Click(object sender, RoutedEventArgs e)
        {
            if (!ValidateForm())
                return;

            try
            {
                if (isEditMode)
                {
                    // Обновление существующей услуги
                    string query = @"
                        UPDATE Service SET 
                            Service_name_str = @name,
                            Service_price_int = @price
                        WHERE ID_Service_int = @serviceId";

                    int rows = DBConnection.ExecuteNonQuery(query,
                        new NpgsqlParameter("@name", txtServiceName.Text),
                        new NpgsqlParameter("@price", decimal.Parse(txtPrice.Text)),
                        new NpgsqlParameter("@serviceId", serviceId));

                    if (rows > 0)
                    {
                        MessageBox.Show("Услуга успешно обновлена", "Успех",
                            MessageBoxButton.OK, MessageBoxImage.Information);
                        this.DialogResult = true;
                        this.Close();
                    }
                }
                else
                {
                    // Создание новой услуги
                    string query = @"
                        INSERT INTO Service 
                            (Service_name_str, Service_price_int)
                        VALUES 
                            (@name, @price)";

                    int rows = DBConnection.ExecuteNonQuery(query,
                        new NpgsqlParameter("@name", txtServiceName.Text),
                        new NpgsqlParameter("@price", decimal.Parse(txtPrice.Text)));

                    if (rows > 0)
                    {
                        MessageBox.Show("Услуга успешно добавлена", "Успех",
                            MessageBoxButton.OK, MessageBoxImage.Information);
                        this.DialogResult = true;
                        this.Close();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка сохранения: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private bool ValidateForm()
        {
            if (string.IsNullOrWhiteSpace(txtServiceName.Text))
            {
                MessageBox.Show("Введите название услуги", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                txtServiceName.Focus();
                return false;
            }

            if (string.IsNullOrWhiteSpace(txtPrice.Text) || !decimal.TryParse(txtPrice.Text, out _))
            {
                MessageBox.Show("Введите корректную цену", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                txtPrice.Focus();
                return false;
            }

            return true;
        }
    }
}