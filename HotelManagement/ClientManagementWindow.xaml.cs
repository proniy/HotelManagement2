using System;
using System.Windows;
using System.Data;
using Npgsql;

namespace HotelManagement
{
    public partial class ClientManagementWindow : Window
    {
        private int clientId = 0;
        private bool isEditMode = false;

        public ClientManagementWindow(int clientId = 0)
        {
            InitializeComponent();
            this.clientId = clientId;
            isEditMode = clientId > 0;

            if (isEditMode)
            {
                txtTitle.Text = "Редактирование клиента";
                LoadClientData();
            }
        }

        private void LoadClientData()
        {
            try
            {
                string query = "SELECT * FROM Client WHERE ID_Client_int = @clientId";
                DataTable clientData = DBConnection.ExecuteQuery(query,
                    new NpgsqlParameter("@clientId", clientId));

                if (clientData.Rows.Count > 0)
                {
                    DataRow row = clientData.Rows[0];

                    txtFullName.Text = row["Client_name_str"].ToString();
                    txtPhone.Text = row["Phone_int"].ToString();
                    txtEmail.Text = row["Mail_str"].ToString();
                    // Примечание: паспортные данные и заметки могут быть в других полях
                    // В реальной базе данных нужно добавить соответствующие поля
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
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
                    // Обновление существующего клиента
                    string query = @"
                        UPDATE Client SET 
                            Client_name_str = @name,
                            Phone_int = @phone,
                            Mail_str = @email
                        WHERE ID_Client_int = @clientId";

                    int rows = DBConnection.ExecuteNonQuery(query,
                        new NpgsqlParameter("@name", txtFullName.Text),
                        new NpgsqlParameter("@phone", txtPhone.Text),
                        new NpgsqlParameter("@email", txtEmail.Text),
                        new NpgsqlParameter("@clientId", clientId));

                    if (rows > 0)
                    {
                        MessageBox.Show("Клиент успешно обновлен", "Успех",
                            MessageBoxButton.OK, MessageBoxImage.Information);
                        this.DialogResult = true;
                        this.Close();
                    }
                }
                else
                {
                    // Создание нового клиента
                    string query = @"
                        INSERT INTO Client 
                            (Client_name_str, Phone_int, Mail_str, Created_date)
                        VALUES 
                            (@name, @phone, @email, CURRENT_TIMESTAMP)";

                    int rows = DBConnection.ExecuteNonQuery(query,
                        new NpgsqlParameter("@name", txtFullName.Text),
                        new NpgsqlParameter("@phone", txtPhone.Text),
                        new NpgsqlParameter("@email", txtEmail.Text));

                    if (rows > 0)
                    {
                        MessageBox.Show("Клиент успешно добавлен", "Успех",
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
            if (string.IsNullOrWhiteSpace(txtFullName.Text))
            {
                MessageBox.Show("Введите ФИО клиента", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                txtFullName.Focus();
                return false;
            }

            if (string.IsNullOrWhiteSpace(txtPhone.Text))
            {
                MessageBox.Show("Введите телефон клиента", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                txtPhone.Focus();
                return false;
            }

            return true;
        }
    }
}