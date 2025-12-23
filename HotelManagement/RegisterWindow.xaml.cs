using System;
using System.Windows;
using System.Windows.Controls;
using Npgsql;

namespace HotelManagement
{
    public partial class RegisterWindow : Window
    {
        private Random random;
        private int captchaNumber1;
        private int captchaNumber2;

        public RegisterWindow()
        {
            InitializeComponent();
            random = new Random();
            GenerateCaptcha();
            EmployeePosition.SelectedIndex = 0;
        }

        private void GenerateCaptcha()
        {
            captchaNumber1 = random.Next(1, 10);
            captchaNumber2 = random.Next(1, 10);
            CaptchaQuestion.Text = $"{captchaNumber1} + {captchaNumber2} = ?";
            CaptchaAnswer.Text = "";
        }

        private bool ValidateCaptcha()
        {
            if (int.TryParse(CaptchaAnswer.Text, out int answer))
            {
                return answer == (captchaNumber1 + captchaNumber2);
            }
            return false;
        }

        private bool ValidateForm()
        {
            if (string.IsNullOrWhiteSpace(EmployeeFullName.Text))
            {
                MessageBox.Show("Введите ФИО", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                EmployeeFullName.Focus();
                return false;
            }

            if (string.IsNullOrWhiteSpace(EmployeePhone.Text))
            {
                MessageBox.Show("Введите телефон", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                EmployeePhone.Focus();
                return false;
            }

            if (string.IsNullOrWhiteSpace(EmployeeEmail.Text))
            {
                MessageBox.Show("Введите email", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                EmployeeEmail.Focus();
                return false;
            }

            if (string.IsNullOrWhiteSpace(EmployeeLogin.Text))
            {
                MessageBox.Show("Введите логин", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                EmployeeLogin.Focus();
                return false;
            }

            if (string.IsNullOrWhiteSpace(EmployeePassword.Password))
            {
                MessageBox.Show("Введите пароль", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                EmployeePassword.Focus();
                return false;
            }

            if (EmployeePassword.Password != EmployeeConfirmPassword.Password)
            {
                MessageBox.Show("Пароли не совпадают", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                EmployeeConfirmPassword.Focus();
                return false;
            }

            if (!ValidateCaptcha())
            {
                MessageBox.Show("Неверный ответ на вопрос безопасности", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                GenerateCaptcha();
                return false;
            }

            return true;
        }

        private void EmployeeRegisterButton_Click(object sender, RoutedEventArgs e)
        {
            if (!ValidateForm()) return;

            try
            {
                string position = (EmployeePosition.SelectedItem as ComboBoxItem).Content.ToString();

                using (var connection = DBConnection.GetConnection())
                {
                    connection.Open();

                    // Начинаем транзакцию
                    using (var transaction = connection.BeginTransaction())
                    {
                        try
                        {
                            // 1. Получаем ID должности
                            string getPostIdQuery = "SELECT ID_Post_int FROM Post WHERE Post_name_str = @position";
                            int postId;

                            using (var postCmd = new NpgsqlCommand(getPostIdQuery, connection, transaction))
                            {
                                postCmd.Parameters.AddWithValue("@position", position);
                                var result = postCmd.ExecuteScalar();

                                if (result == null)
                                {
                                    // Создаем новую должность
                                    string insertPostQuery = "INSERT INTO Post (Post_name_str) VALUES (@position) RETURNING ID_Post_int";
                                    using (var insertPostCmd = new NpgsqlCommand(insertPostQuery, connection, transaction))
                                    {
                                        insertPostCmd.Parameters.AddWithValue("@position", position);
                                        postId = Convert.ToInt32(insertPostCmd.ExecuteScalar());
                                    }
                                }
                                else
                                {
                                    postId = Convert.ToInt32(result);
                                }
                            }

                            // 2. Создаем сотрудника
                            string insertEmployeeQuery = @"
                                INSERT INTO Employee (ID_Post_int, Employee_name_str, Phone_int, Mail_str, Post_str) 
                                VALUES (@postId, @fullName, @phone, @email, @position) 
                                RETURNING ID_Employee_int";

                            int employeeId;
                            using (var empCmd = new NpgsqlCommand(insertEmployeeQuery, connection, transaction))
                            {
                                empCmd.Parameters.AddWithValue("@postId", postId);
                                empCmd.Parameters.AddWithValue("@fullName", EmployeeFullName.Text.Trim());
                                empCmd.Parameters.AddWithValue("@phone", EmployeePhone.Text.Trim());
                                empCmd.Parameters.AddWithValue("@email", EmployeeEmail.Text.Trim());
                                empCmd.Parameters.AddWithValue("@position", position);

                                employeeId = Convert.ToInt32(empCmd.ExecuteScalar());
                            }

                            // 3. Создаем учетную запись
                            string accountType = position == "Администратор" ? "Admin" : "Employee";
                            string insertUserQuery = @"
                                INSERT INTO UserAccounts (ID_Employee_int, Login, Password, Account_Type, Is_Active) 
                                VALUES (@employeeId, @login, @password, @accountType, TRUE)";

                            using (var userCmd = new NpgsqlCommand(insertUserQuery, connection, transaction))
                            {
                                userCmd.Parameters.AddWithValue("@employeeId", employeeId);
                                userCmd.Parameters.AddWithValue("@login", EmployeeLogin.Text.Trim());
                                userCmd.Parameters.AddWithValue("@password", EmployeePassword.Password);
                                userCmd.Parameters.AddWithValue("@accountType", accountType);

                                userCmd.ExecuteNonQuery();
                            }

                            transaction.Commit();

                            MessageBox.Show("Регистрация успешна! Теперь вы можете войти в систему.",
                                "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                            this.DialogResult = true;
                            this.Close();
                        }
                        catch (PostgresException ex) when (ex.SqlState == "23505") // Ошибка уникальности
                        {
                            transaction.Rollback();
                            MessageBox.Show("Этот логин уже занят", "Ошибка",
                                MessageBoxButton.OK, MessageBoxImage.Warning);
                            EmployeeLogin.Focus();
                        }
                        catch (Exception ex)
                        {
                            transaction.Rollback();
                            throw ex;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка регистрации: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void EmployeeCancelButton_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
            this.Close();
        }
    }
}