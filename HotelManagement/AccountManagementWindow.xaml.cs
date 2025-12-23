using System;
using System.Windows;
using System.Windows.Controls;
using System.Data;
using Npgsql;

namespace HotelManagement
{
    public partial class AccountManagementWindow : Window
    {
        private int accountId = -1; // -1 = новый аккаунт, >0 = редактирование
        private DataTable employeesData;

        public AccountManagementWindow()
        {
            InitializeComponent();
            InitializeWindow();
        }

        public AccountManagementWindow(int accountId)
        {
            InitializeComponent();
            this.accountId = accountId;
            InitializeWindow();
            LoadAccountData();
        }

        private void InitializeWindow()
        {
            LoadEmployees();
            LoadRoles();
            cmbRole.SelectedIndex = 0;

            if (accountId > 0)
            {
                Title = "Редактирование учетной записи";
                txtTitle.Text = "Редактирование учетной записи";
            }
            else
            {
                Title = "Добавление учетной записи";
                txtTitle.Text = "Добавление учетной записи";
                chkIsActive.IsChecked = true;
            }
        }

        private void LoadEmployees()
        {
            try
            {
                string query = @"
                    SELECT e.ID_Employee_int, e.Employee_name_str, p.Post_name_str
                    FROM Employee e
                    LEFT JOIN Post p ON e.ID_Post_int = p.ID_Post_int
                    WHERE e.ID_Employee_int NOT IN (
                        SELECT ua.ID_Employee_int 
                        FROM UserAccounts ua 
                        WHERE ua.ID_Employee_int IS NOT NULL
                        AND (@accountId = -1 OR ua.ID_User != @accountId)
                    )
                    ORDER BY e.Employee_name_str";

                employeesData = DBConnection.ExecuteQuery(query,
                    new NpgsqlParameter("@accountId", accountId));

                // Добавляем пустой вариант
                cmbEmployee.Items.Add(new ComboBoxItem
                {
                    Content = "Не привязано",
                    Tag = -1
                });

                foreach (DataRow row in employeesData.Rows)
                {
                    string displayText = $"{row["Employee_name_str"]} ({row["Post_name_str"]})";
                    cmbEmployee.Items.Add(new ComboBoxItem
                    {
                        Content = displayText,
                        Tag = row["ID_Employee_int"]
                    });
                }

                cmbEmployee.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки сотрудников: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadRoles()
        {
            cmbRole.Items.Clear();
            cmbRole.Items.Add("Admin");
            cmbRole.Items.Add("Employee");
            cmbRole.Items.Add("Client");
        }

        private void LoadAccountData()
        {
            try
            {
                string query = @"
                    SELECT u.*, e.ID_Employee_int, e.Employee_name_str
                    FROM UserAccounts u
                    LEFT JOIN Employee e ON u.ID_Employee_int = e.ID_Employee_int
                    WHERE u.ID_User = @accountId";

                DataTable accountData = DBConnection.ExecuteQuery(query,
                    new NpgsqlParameter("@accountId", accountId));

                if (accountData.Rows.Count > 0)
                {
                    DataRow row = accountData.Rows[0];

                    txtLogin.Text = row["Login"].ToString();
                    txtPassword.Password = "";
                    cmbRole.Text = row["Account_type"].ToString();
                    chkIsActive.IsChecked = Convert.ToBoolean(row["Is_Active"]);

                    // Выбираем сотрудника, если привязан
                    if (row["ID_Employee_int"] != DBNull.Value)
                    {
                        int employeeId = Convert.ToInt32(row["ID_Employee_int"]);
                        foreach (ComboBoxItem item in cmbEmployee.Items)
                        {
                            if (item.Tag is int id && id == employeeId)
                            {
                                cmbEmployee.SelectedItem = item;
                                break;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных учетной записи: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                DialogResult = false;
            }
        }

        private bool ValidateInput()
        {
            if (string.IsNullOrWhiteSpace(txtLogin.Text))
            {
                MessageBox.Show("Введите логин", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                txtLogin.Focus();
                return false;
            }

            if (accountId <= 0 && string.IsNullOrWhiteSpace(txtPassword.Password))
            {
                MessageBox.Show("Введите пароль", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                txtPassword.Focus();
                return false;
            }

            if (string.IsNullOrWhiteSpace(cmbRole.Text))
            {
                MessageBox.Show("Выберите роль", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                cmbRole.Focus();
                return false;
            }

            // Проверка уникальности логина
            try
            {
                string checkQuery = "SELECT COUNT(*) FROM UserAccounts WHERE Login = @login";
                if (accountId > 0)
                {
                    checkQuery += " AND ID_User != @accountId";
                }

                object count = DBConnection.ExecuteScalar(checkQuery,
                    new NpgsqlParameter("@login", txtLogin.Text.Trim()),
                    new NpgsqlParameter("@accountId", accountId));

                if (Convert.ToInt32(count) > 0)
                {
                    MessageBox.Show("Пользователь с таким логином уже существует", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    txtLogin.Focus();
                    return false;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка проверки логина: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }

            return true;
        }

        private void btnSave_Click(object sender, RoutedEventArgs e)
        {
            if (!ValidateInput())
                return;

            try
            {
                int? employeeId = null;
                if (cmbEmployee.SelectedItem is ComboBoxItem selectedItem && selectedItem.Tag is int id && id > 0)
                {
                    employeeId = id;
                }

                if (accountId > 0)
                {
                    // Редактирование существующей записи
                    string query = @"
                        UPDATE UserAccounts 
                        SET Login = @login, 
                            Account_type = @role,
                            ID_Employee_int = @employeeId,
                            Is_Active = @isActive
                        WHERE ID_User = @accountId";

                    int rows = DBConnection.ExecuteNonQuery(query,
                        new NpgsqlParameter("@login", txtLogin.Text.Trim()),
                        new NpgsqlParameter("@role", cmbRole.Text),
                        new NpgsqlParameter("@employeeId", employeeId ?? (object)DBNull.Value),
                        new NpgsqlParameter("@isActive", chkIsActive.IsChecked ?? true),
                        new NpgsqlParameter("@accountId", accountId));

                    // Если введен новый пароль - обновляем его
                    if (!string.IsNullOrWhiteSpace(txtPassword.Password))
                    {
                        string passwordQuery = "UPDATE UserAccounts SET Password = @password WHERE ID_User = @accountId";
                        DBConnection.ExecuteNonQuery(passwordQuery,
                            new NpgsqlParameter("@password", txtPassword.Password),
                            new NpgsqlParameter("@accountId", accountId));
                    }

                    if (rows > 0)
                    {
                        MessageBox.Show("Учетная запись успешно обновлена", "Успех",
                            MessageBoxButton.OK, MessageBoxImage.Information);
                        DialogResult = true;
                    }
                }
                else
                {
                    // Добавление новой записи
                    string query = @"
                        INSERT INTO UserAccounts (Login, Password, Account_type, ID_Employee_int, Is_Active, Created_date)
                        VALUES (@login, @password, @role, @employeeId, @isActive, CURRENT_TIMESTAMP)";

                    int rows = DBConnection.ExecuteNonQuery(query,
                        new NpgsqlParameter("@login", txtLogin.Text.Trim()),
                        new NpgsqlParameter("@password", txtPassword.Password),
                        new NpgsqlParameter("@role", cmbRole.Text),
                        new NpgsqlParameter("@employeeId", employeeId ?? (object)DBNull.Value),
                        new NpgsqlParameter("@isActive", chkIsActive.IsChecked ?? true));

                    if (rows > 0)
                    {
                        MessageBox.Show("Учетная запись успешно создана", "Успех",
                            MessageBoxButton.OK, MessageBoxImage.Information);
                        DialogResult = true;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка сохранения учетной записи: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }

        private void btnGeneratePassword_Click(object sender, RoutedEventArgs e)
        {
            txtPassword.Password = GenerateRandomPassword();
            MessageBox.Show("Пароль сгенерирован и скопирован в поле ввода", "Генерация пароля",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private string GenerateRandomPassword()
        {
            const string chars = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789!@#$%^&*";
            var random = new Random();
            char[] password = new char[8];

            for (int i = 0; i < 8; i++)
            {
                password[i] = chars[random.Next(chars.Length)];
            }

            return new string(password);
        }

        private void txtLogin_TextChanged(object sender, TextChangedEventArgs e)
        {
            ValidateLoginAvailability();
        }

        private void ValidateLoginAvailability()
        {
            if (string.IsNullOrWhiteSpace(txtLogin.Text))
            {
                txtLoginValidation.Text = "";
                return;
            }

            try
            {
                string checkQuery = "SELECT COUNT(*) FROM UserAccounts WHERE Login = @login";
                if (accountId > 0)
                {
                    checkQuery += " AND ID_User != @accountId";
                }

                object count = DBConnection.ExecuteScalar(checkQuery,
                    new NpgsqlParameter("@login", txtLogin.Text.Trim()),
                    new NpgsqlParameter("@accountId", accountId));

                if (Convert.ToInt32(count) > 0)
                {
                    txtLoginValidation.Text = "⚠ Этот логин уже занят";
                    txtLoginValidation.Foreground = System.Windows.Media.Brushes.Red;
                }
                else
                {
                    txtLoginValidation.Text = "✓ Логин доступен";
                    txtLoginValidation.Foreground = System.Windows.Media.Brushes.Green;
                }
            }
            catch
            {
                txtLoginValidation.Text = "";
            }
        }
    }
}