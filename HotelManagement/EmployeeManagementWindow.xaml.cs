using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Data;
using Npgsql;

namespace HotelManagement
{
    public partial class EmployeeManagementWindow : Window
    {
        private int employeeId = 0;
        private bool isEditMode = false;

        public EmployeeManagementWindow(int employeeId = 0)
        {
            InitializeComponent();
            this.employeeId = employeeId;
            isEditMode = employeeId > 0;

            if (isEditMode)
            {
                txtTitle.Text = "Редактирование сотрудника";
                LoadEmployeeData();
            }
        }

        private void LoadEmployeeData()
        {
            try
            {
                string query = @"
                    SELECT e.*, p.Post_name_str
                    FROM Employee e
                    LEFT JOIN Post p ON e.ID_Post_int = p.ID_Post_int
                    WHERE e.ID_Employee_int = @employeeId";

                DataTable employeeData = DBConnection.ExecuteQuery(query,
                    new NpgsqlParameter("@employeeId", employeeId));

                if (employeeData.Rows.Count > 0)
                {
                    DataRow row = employeeData.Rows[0];

                    txtFullName.Text = row["Employee_name_str"].ToString();

                    // Установка должности
                    string position = row["Post_str"]?.ToString() ?? row["Post_name_str"]?.ToString();
                    if (!string.IsNullOrEmpty(position))
                    {
                        foreach (ComboBoxItem item in cmbPosition.Items)
                        {
                            if (item.Content.ToString() == position)
                            {
                                cmbPosition.SelectedItem = item;
                                break;
                            }
                        }
                    }

                    txtPhone.Text = row["Phone_int"].ToString();
                    txtEmail.Text = row["Mail_str"].ToString();

                    // Дата приема
                    if (row["Created_date"] != DBNull.Value)
                    {
                        dpHireDate.SelectedDate = Convert.ToDateTime(row["Created_date"]);
                    }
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
                // Сначала получаем ID должности
                int postId = GetPostId((cmbPosition.SelectedItem as ComboBoxItem)?.Content.ToString());

                if (isEditMode)
                {
                    // Обновление существующего сотрудника
                    string query = @"
                        UPDATE Employee SET 
                            ID_Post_int = @postId,
                            Employee_name_str = @name,
                            Phone_int = @phone,
                            Mail_str = @email,
                            Post_str = @postName
                        WHERE ID_Employee_int = @employeeId";

                    int rows = DBConnection.ExecuteNonQuery(query,
                        new NpgsqlParameter("@postId", postId > 0 ? (object)postId : DBNull.Value),
                        new NpgsqlParameter("@name", txtFullName.Text),
                        new NpgsqlParameter("@phone", txtPhone.Text),
                        new NpgsqlParameter("@email", txtEmail.Text),
                        new NpgsqlParameter("@postName", (cmbPosition.SelectedItem as ComboBoxItem)?.Content.ToString()),
                        new NpgsqlParameter("@employeeId", employeeId));

                    if (rows > 0)
                    {
                        MessageBox.Show("Сотрудник успешно обновлен", "Успех",
                            MessageBoxButton.OK, MessageBoxImage.Information);
                        this.DialogResult = true;
                        this.Close();
                    }
                }
                else
                {
                    // Создание нового сотрудника
                    string query = @"
                        INSERT INTO Employee 
                            (ID_Post_int, Employee_name_str, Phone_int, Mail_str, Post_str, Created_date)
                        VALUES 
                            (@postId, @name, @phone, @email, @postName, CURRENT_TIMESTAMP)";

                    int rows = DBConnection.ExecuteNonQuery(query,
                        new NpgsqlParameter("@postId", postId > 0 ? (object)postId : DBNull.Value),
                        new NpgsqlParameter("@name", txtFullName.Text),
                        new NpgsqlParameter("@phone", txtPhone.Text),
                        new NpgsqlParameter("@email", txtEmail.Text),
                        new NpgsqlParameter("@postName", (cmbPosition.SelectedItem as ComboBoxItem)?.Content.ToString()));

                    if (rows > 0)
                    {
                        MessageBox.Show("Сотрудник успешно добавлен", "Успех",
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

        private int GetPostId(string postName)
        {
            try
            {
                string query = "SELECT ID_Post_int FROM Post WHERE Post_name_str = @postName";
                object result = DBConnection.ExecuteScalar(query,
                    new NpgsqlParameter("@postName", postName));

                if (result != null)
                {
                    return Convert.ToInt32(result);
                }

                // Если должность не найдена, создаем новую
                query = "INSERT INTO Post (Post_name_str) VALUES (@postName) RETURNING ID_Post_int";
                result = DBConnection.ExecuteScalar(query,
                    new NpgsqlParameter("@postName", postName));

                return Convert.ToInt32(result);
            }
            catch
            {
                return 0;
            }
        }

        private bool ValidateForm()
        {
            if (string.IsNullOrWhiteSpace(txtFullName.Text))
            {
                MessageBox.Show("Введите ФИО сотрудника", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                txtFullName.Focus();
                return false;
            }

            if (cmbPosition.SelectedItem == null)
            {
                MessageBox.Show("Выберите должность", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                cmbPosition.Focus();
                return false;
            }

            if (string.IsNullOrWhiteSpace(txtPhone.Text))
            {
                MessageBox.Show("Введите телефон сотрудника", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                txtPhone.Focus();
                return false;
            }

            return true;
        }
    }
}