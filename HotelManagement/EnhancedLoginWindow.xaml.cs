using System;
using System.Windows;
using System.Data;
using System.Collections.Concurrent;

namespace HotelManagement
{
    public partial class EnhancedLoginWindow : Window
    {
        // Словарь для хранения количества неудачных попыток входа по пользователю
        private static ConcurrentDictionary<string, int> failedAttempts = new ConcurrentDictionary<string, int>();

        public EnhancedLoginWindow()
        {
            InitializeComponent();

            if (!DBConnection.TestConnection())
            {
                MessageBox.Show("Ошибка подключения к базе данных. Проверьте настройки подключения.",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnLogin_Click(object sender, RoutedEventArgs e)
        {
            string username = txtUsername.Text.Trim();
            string password = txtPassword.Password;

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                MessageBox.Show("Введите логин и пароль", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Проверяем, не заблокирован ли аккаунт из-за множества неудачных попыток
            if (failedAttempts.ContainsKey(username) && failedAttempts[username] >= 5)
            {
                MessageBox.Show("Аккаунт временно заблокирован из-за 5 неудачных попыток входа. Обратитесь к администратору.",
                    "Аккаунт заблокирован", MessageBoxButton.OK, MessageBoxImage.Error);
                txtPassword.Password = "";
                return;
            }

            // Показываем капчу-пазл
            CaptchaPuzzleWindow captchaWindow = new CaptchaPuzzleWindow();
            captchaWindow.Owner = this;
            var captchaResult = captchaWindow.ShowDialog();

            if (captchaResult != true)
            {
                MessageBox.Show("Необходимо пройти проверку безопасности", "Требуется проверка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                // Проверяем учетные данные и активность аккаунта
                string query = @"
                    SELECT u.*, 
                           COALESCE(e.Employee_name_str, c.Client_name_str) as FullName,
                           CASE 
                               WHEN u.Account_Type = 'Admin' THEN 'Администратор'
                               WHEN u.Account_Type = 'Employee' THEN 'Сотрудник'
                               ELSE 'Клиент'
                           END as RoleDisplay,
                           e.ID_Employee_int,
                           c.ID_Client_int,
                           u.Failed_Login_Attempts
                    FROM UserAccounts u
                    LEFT JOIN Employee e ON u.ID_Employee_int = e.ID_Employee_int
                    LEFT JOIN Client c ON u.ID_Employee_int IS NULL AND u.Account_Type = 'Client'
                    WHERE u.Login = @login";

                var dt = DBConnection.ExecuteQuery(query,
                    new Npgsql.NpgsqlParameter("@login", username));

                if (dt.Rows.Count == 0)
                {
                    RecordFailedAttempt(username);
                    MessageBox.Show("Неверный логин или пароль", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    txtPassword.Password = "";
                    txtPassword.Focus();
                    return;
                }

                var row = dt.Rows[0];

                // Проверка активности аккаунта
                bool isActive = Convert.ToBoolean(row["Is_Active"]);
                if (!isActive)
                {
                    string lockoutReason = row["Lockout_Reason"] != DBNull.Value ?
                                          row["Lockout_Reason"].ToString() : "Причина не указана";
                    string lockoutDate = row["Lockout_Date"] != DBNull.Value ?
                                        Convert.ToDateTime(row["Lockout_Date"]).ToString("dd.MM.yyyy HH:mm") : "неизвестно";

                    MessageBox.Show($"Аккаунт деактивирован.\nПричина: {lockoutReason}\nДата блокировки: {lockoutDate}\nОбратитесь к администратору.",
                        "Аккаунт не активен", MessageBoxButton.OK, MessageBoxImage.Error);
                    txtPassword.Password = "";
                    txtPassword.Focus();
                    return;
                }

                // Проверка пароля
                string storedPassword = row["password"].ToString();
                if (storedPassword != password)
                {
                    RecordFailedAttempt(username);
                    RecordFailedAttemptInDB(username);

                    // Получаем текущее количество неудачных попыток
                    int attempts = failedAttempts.ContainsKey(username) ? failedAttempts[username] : 0;
                    int dbAttempts = Convert.ToInt32(row["Failed_Login_Attempts"]);
                    int totalAttempts = Math.Max(attempts, dbAttempts + 1);
                    int remainingAttempts = 5 - totalAttempts;

                    // Если это 5-я неудачная попытка, блокируем аккаунт в базе данных
                    if (totalAttempts >= 5)
                    {
                        BlockAccount(username);
                        MessageBox.Show("Аккаунт заблокирован из-за 5 неудачных попыток входа. Обратитесь к администратору.",
                            "Аккаунт заблокирован", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                    else
                    {
                        MessageBox.Show($"Неверный пароль. Осталось попыток: {remainingAttempts}",
                            "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    }

                    txtPassword.Password = "";
                    txtPassword.Focus();
                    return;
                }

                // Если пароль верный, сбрасываем счетчик неудачных попыток
                ResetFailedAttempts(username);
                ResetFailedAttemptsInDB(username);

                // Успешный вход
                int userId = Convert.ToInt32(row["ID_User"]);
                string fullName = row["FullName"].ToString();
                string roleDisplay = row["RoleDisplay"].ToString();
                string accountType = row["Account_Type"].ToString();

                UserSession.CurrentUser = new User
                {
                    Id = userId,
                    Name = fullName,
                    UserType = roleDisplay,
                    Login = username,
                    EmployeeId = row["ID_Employee_int"] != DBNull.Value ?
                                 Convert.ToInt32(row["ID_Employee_int"]) : 0,
                    ClientId = row["ID_Client_int"] != DBNull.Value ?
                               Convert.ToInt32(row["ID_Client_int"]) : 0
                };

                // Записываем время последнего входа
                UpdateLastLoginTime(userId);

                MessageBox.Show($"Добро пожаловать, {fullName}!\nВаша роль: {roleDisplay}",
                    "Успешный вход", MessageBoxButton.OK, MessageBoxImage.Information);

                // Открываем соответствующее окно
                if (accountType == "Client")
                {
                    ClientMainWindow clientWindow = new ClientMainWindow();
                    clientWindow.Show();
                }
                else
                {
                    AdminDashboard adminWindow = new AdminDashboard();
                    adminWindow.Show();
                }

                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при входе: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        #region Методы для обработки неудачных попыток входа

        // Метод для записи неудачной попытки в памяти приложения
        private void RecordFailedAttempt(string username)
        {
            failedAttempts.AddOrUpdate(username, 1, (key, oldValue) => oldValue + 1);
        }

        // Метод для записи неудачной попытки в базе данных
        private void RecordFailedAttemptInDB(string username)
        {
            try
            {
                string query = @"
                    UPDATE UserAccounts 
                    SET Failed_Login_Attempts = Failed_Login_Attempts + 1,
                        Last_Failed_Login = @lastFailedLogin
                    WHERE Login = @login";

                DBConnection.ExecuteNonQuery(query,
                    new Npgsql.NpgsqlParameter("@login", username),
                    new Npgsql.NpgsqlParameter("@lastFailedLogin", DateTime.Now));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка при записи неудачной попытки в БД: {ex.Message}");
            }
        }

        // Метод для сброса счетчика неудачных попыток в памяти приложения
        private void ResetFailedAttempts(string username)
        {
            failedAttempts.TryRemove(username, out _);
        }

        // Метод для сброса счетчика неудачных попыток в базе данных
        private void ResetFailedAttemptsInDB(string username)
        {
            try
            {
                string query = @"
                    UPDATE UserAccounts 
                    SET Failed_Login_Attempts = 0,
                        Last_Failed_Login = NULL
                    WHERE Login = @login";

                DBConnection.ExecuteNonQuery(query,
                    new Npgsql.NpgsqlParameter("@login", username));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка при сбросе счетчика попыток в БД: {ex.Message}");
            }
        }

        // Метод для блокировки аккаунта в базе данных
        private void BlockAccount(string username)
        {
            try
            {
                string updateQuery = @"
                    UPDATE UserAccounts 
                    SET Is_Active = FALSE, 
                        Failed_Login_Attempts = 5,
                        Lockout_Reason = 'Превышено количество неудачных попыток входа',
                        Lockout_Date = @lockoutDate
                    WHERE Login = @login";

                int rowsAffected = DBConnection.ExecuteNonQuery(updateQuery,
                    new Npgsql.NpgsqlParameter("@login", username),
                    new Npgsql.NpgsqlParameter("@lockoutDate", DateTime.Now));

                if (rowsAffected > 0)
                {
                    Console.WriteLine($"Аккаунт {username} заблокирован из-за 5 неудачных попыток входа.");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка при блокировке аккаунта: {ex.Message}");
            }
        }

        // Метод для обновления времени последнего входа
        private void UpdateLastLoginTime(int userId)
        {
            try
            {
                string updateQuery = @"
                    UPDATE UserAccounts 
                    SET Last_Login_Date = @lastLoginDate
                    WHERE ID_User = @userId";

                DBConnection.ExecuteNonQuery(updateQuery,
                    new Npgsql.NpgsqlParameter("@userId", userId),
                    new Npgsql.NpgsqlParameter("@lastLoginDate", DateTime.Now));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка при обновлении времени входа: {ex.Message}");
            }
        }

        #endregion

        private void btnRegisterClient_Click(object sender, RoutedEventArgs e)
        {
            RegisterClientWindow registerWindow = new RegisterClientWindow();
            registerWindow.Owner = this;
            registerWindow.ShowDialog();
        }

        private void btnGuest_Click(object sender, RoutedEventArgs e)
        {
            UserSession.CurrentUser = new User
            {
                Id = 0,
                Name = "Гость",
                UserType = "Админ",
                Login = "guest"
            };

            ClientMainWindow clientWindow = new ClientMainWindow();
            clientWindow.Show();
            this.Close();
        }

        private void txtUsername_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            // Очищаем подсветку при изменении логина
            txtUsername.Background = System.Windows.Media.Brushes.White;
        }

        private void txtPassword_PasswordChanged(object sender, RoutedEventArgs e)
        {
            // Очищаем подсветку при изменении пароля
            txtPassword.Background = System.Windows.Media.Brushes.White;
        }
    }
}