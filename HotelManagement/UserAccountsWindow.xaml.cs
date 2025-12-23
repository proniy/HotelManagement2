using System;
using System.Windows;
using System.Windows.Controls;
using System.Data;
using Npgsql;

namespace HotelManagement
{
    public partial class UserAccountsWindow : Window
    {
        public UserAccountsWindow()
        {
            InitializeComponent();
            LoadAccounts();
        }

        private void LoadAccounts()
        {
            try
            {
                string query = @"
                    SELECT u.*, 
                           COALESCE(e.Employee_name_str, 'Клиент') as Employee_name
                    FROM UserAccounts u
                    LEFT JOIN Employee e ON u.ID_Employee_int = e.ID_Employee_int
                    ORDER BY u.ID_User";

                DataTable accounts = DBConnection.ExecuteQuery(query);
                dgAccounts.ItemsSource = accounts.DefaultView;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки учетных записей: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnAddAccount_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Функция добавления учетной записи будет реализована в следующей версии",
                "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void btnEditAccount_Click(object sender, RoutedEventArgs e)
        {
            if (dgAccounts.SelectedItem != null)
            {
                DataRowView row = (DataRowView)dgAccounts.SelectedItem;
                MessageBox.Show($"Редактирование учетной записи {row["Login"]}",
                    "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
                MessageBox.Show("Выберите учетную запись для редактирования", "Информация",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void btnToggleActive_Click(object sender, RoutedEventArgs e)
        {
            if (dgAccounts.SelectedItem != null)
            {
                DataRowView row = (DataRowView)dgAccounts.SelectedItem;
                int userId = Convert.ToInt32(row["ID_User"]);
                bool isActive = Convert.ToBoolean(row["Is_Active"]);
                string login = row["Login"].ToString();

                var result = MessageBox.Show($"Вы уверены, что хотите {(isActive ? "деактивировать" : "активировать")} учетную запись {login}?",
                    "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    try
                    {
                        string query = "UPDATE UserAccounts SET Is_Active = @isActive WHERE ID_User = @userId";
                        int rows = DBConnection.ExecuteNonQuery(query,
                            new NpgsqlParameter("@isActive", !isActive),
                            new NpgsqlParameter("@userId", userId));

                        if (rows > 0)
                        {
                            MessageBox.Show($"Учетная запись успешно {(isActive ? "деактивирована" : "активирована")}", "Успех",
                                MessageBoxButton.OK, MessageBoxImage.Information);
                            LoadAccounts();
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка",
                            MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            else
            {
                MessageBox.Show("Выберите учетную запись", "Информация",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void btnResetPassword_Click(object sender, RoutedEventArgs e)
        {
            if (dgAccounts.SelectedItem != null)
            {
                DataRowView row = (DataRowView)dgAccounts.SelectedItem;
                string login = row["Login"].ToString();

                var result = MessageBox.Show($"Сбросить пароль для учетной записи {login} на 'password123'?",
                    "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    try
                    {
                        string query = "UPDATE UserAccounts SET Password = 'password123' WHERE Login = @login";
                        int rows = DBConnection.ExecuteNonQuery(query,
                            new NpgsqlParameter("@login", login));

                        if (rows > 0)
                        {
                            MessageBox.Show("Пароль успешно сброшен на 'password123'", "Успех",
                                MessageBoxButton.OK, MessageBoxImage.Information);
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка",
                            MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            else
            {
                MessageBox.Show("Выберите учетную запись", "Информация",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
    }
}