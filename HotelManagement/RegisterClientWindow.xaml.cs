using System;
using System.Windows;
using System.Data;

namespace HotelManagement
{
    public partial class RegisterClientWindow : Window
    {
        public RegisterClientWindow()
        {
            InitializeComponent();
        }

        private void btnRegister_Click(object sender, RoutedEventArgs e)
        {
            // Проверка введенных данных
            if (string.IsNullOrWhiteSpace(txtFullName.Text))
            {
                MessageBox.Show("Введите ФИО", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                txtFullName.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(txtPhone.Text))
            {
                MessageBox.Show("Введите телефон", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                txtPhone.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(txtLogin.Text))
            {
                MessageBox.Show("Введите логин", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                txtLogin.Focus();
                return;
            }

            if (txtPassword.Password.Length < 6)
            {
                MessageBox.Show("Пароль должен содержать минимум 6 символов", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                txtPassword.Focus();
                return;
            }

            if (txtPassword.Password != txtConfirmPassword.Password)
            {
                MessageBox.Show("Пароли не совпадают", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                txtConfirmPassword.Focus();
                return;
            }

            if (chkAgreement.IsChecked != true)
            {
                MessageBox.Show("Необходимо принять условия использования", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                // Проверяем, не занят ли логин
                string checkLoginQuery = "SELECT COUNT(*) FROM UserAccounts WHERE Login = @login";
                var checkResult = DBConnection.ExecuteScalar(checkLoginQuery,
                    new Npgsql.NpgsqlParameter("@login", txtLogin.Text.Trim()));

                if (Convert.ToInt32(checkResult) > 0)
                {
                    MessageBox.Show("Этот логин уже занят", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    txtLogin.Focus();
                    return;
                }

                // Создаем клиента
                string insertClientQuery = @"
                    INSERT INTO Client (Client_name_str, Phone_int, Mail_str)
                    VALUES (@name, @phone, @email)
                    RETURNING ID_Client_int";

                var clientId = DBConnection.ExecuteScalar(insertClientQuery,
                    new Npgsql.NpgsqlParameter("@name", txtFullName.Text.Trim()),
                    new Npgsql.NpgsqlParameter("@phone", txtPhone.Text.Trim()),
                    new Npgsql.NpgsqlParameter("@email", txtEmail.Text.Trim()));

                // Создаем учетную запись
                string insertUserQuery = @"
                    INSERT INTO UserAccounts (Login, Password, Account_Type, Is_Active)
                    VALUES (@login, @password, 'Client', TRUE)";

                int rows = DBConnection.ExecuteNonQuery(insertUserQuery,
                    new Npgsql.NpgsqlParameter("@login", txtLogin.Text.Trim()),
                    new Npgsql.NpgsqlParameter("@password", txtPassword.Password));

                if (rows > 0)
                {
                    MessageBox.Show("Регистрация успешно завершена!", "Успех",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                    this.DialogResult = true;
                    this.Close();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка регистрации: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
            this.Close();
        }
    }
}