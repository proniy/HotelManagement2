using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Data;
using Npgsql;

namespace HotelManagement
{
    public partial class RoomManagementWindow : Window
    {
        private int roomId = 0;
        private bool isEditMode = false;

        public RoomManagementWindow(int roomId = 0)
        {
            InitializeComponent();
            this.roomId = roomId;
            isEditMode = roomId > 0;

            if (isEditMode)
            {
                txtTitle.Text = "Редактирование номера";
                LoadRoomData();
            }
        }

        private void LoadRoomData()
        {
            try
            {
                string query = "SELECT * FROM Room WHERE ID_Room_int = @roomId";
                DataTable roomData = DBConnection.ExecuteQuery(query,
                    new NpgsqlParameter("@roomId", roomId));

                if (roomData.Rows.Count > 0)
                {
                    DataRow row = roomData.Rows[0];

                    txtRoomNumber.Text = row["Room_number_str"].ToString();

                    // Устанавливаем тип комнаты
                    foreach (ComboBoxItem item in cmbRoomType.Items)
                    {
                        if (item.Content.ToString() == row["Room_type"].ToString())
                        {
                            cmbRoomType.SelectedItem = item;
                            break;
                        }
                    }

                    txtPrice.Text = row["Price_per_night"].ToString();
                    txtCapacity.Text = row["Capacity"].ToString();

                    // Устанавливаем статус
                    foreach (ComboBoxItem item in cmbStatus.Items)
                    {
                        if (item.Content.ToString() == row["Status"].ToString())
                        {
                            cmbStatus.SelectedItem = item;
                            break;
                        }
                    }

                    txtDescription.Text = row["Description"].ToString();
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
                    // Обновление существующей записи
                    string query = @"
                        UPDATE Room SET 
                            Room_number_str = @number,
                            Room_type = @type,
                            Price_per_night = @price,
                            Capacity = @capacity,
                            Status = @status,
                            Description = @description
                        WHERE ID_Room_int = @roomId";

                    int rows = DBConnection.ExecuteNonQuery(query,
                        new NpgsqlParameter("@number", txtRoomNumber.Text),
                        new NpgsqlParameter("@type", (cmbRoomType.SelectedItem as ComboBoxItem)?.Content.ToString()),
                        new NpgsqlParameter("@price", decimal.Parse(txtPrice.Text)),
                        new NpgsqlParameter("@capacity", int.Parse(txtCapacity.Text)),
                        new NpgsqlParameter("@status", (cmbStatus.SelectedItem as ComboBoxItem)?.Content.ToString()),
                        new NpgsqlParameter("@description", txtDescription.Text),
                        new NpgsqlParameter("@roomId", roomId));

                    if (rows > 0)
                    {
                        MessageBox.Show("Номер успешно обновлен", "Успех",
                            MessageBoxButton.OK, MessageBoxImage.Information);
                        this.DialogResult = true;
                        this.Close();
                    }
                }
                else
                {
                    // Создание новой записи
                    string query = @"
                        INSERT INTO Room 
                            (Room_number_str, Room_type, Price_per_night, Capacity, Status, Description)
                        VALUES 
                            (@number, @type, @price, @capacity, @status, @description)";

                    int rows = DBConnection.ExecuteNonQuery(query,
                        new NpgsqlParameter("@number", txtRoomNumber.Text),
                        new NpgsqlParameter("@type", (cmbRoomType.SelectedItem as ComboBoxItem)?.Content.ToString()),
                        new NpgsqlParameter("@price", decimal.Parse(txtPrice.Text)),
                        new NpgsqlParameter("@capacity", int.Parse(txtCapacity.Text)),
                        new NpgsqlParameter("@status", (cmbStatus.SelectedItem as ComboBoxItem)?.Content.ToString()),
                        new NpgsqlParameter("@description", txtDescription.Text));

                    if (rows > 0)
                    {
                        MessageBox.Show("Номер успешно добавлен", "Успех",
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
            if (string.IsNullOrWhiteSpace(txtRoomNumber.Text))
            {
                MessageBox.Show("Введите номер комнаты", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                txtRoomNumber.Focus();
                return false;
            }

            if (cmbRoomType.SelectedItem == null)
            {
                MessageBox.Show("Выберите тип комнаты", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                cmbRoomType.Focus();
                return false;
            }

            if (string.IsNullOrWhiteSpace(txtPrice.Text) || !decimal.TryParse(txtPrice.Text, out _))
            {
                MessageBox.Show("Введите корректную цену", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                txtPrice.Focus();
                return false;
            }

            if (string.IsNullOrWhiteSpace(txtCapacity.Text) || !int.TryParse(txtCapacity.Text, out _))
            {
                MessageBox.Show("Введите корректную вместимость", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                txtCapacity.Focus();
                return false;
            }

            return true;
        }
    }
}