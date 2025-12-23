using System;
using System.Windows;
using System.Windows.Controls;
using System.Data;
using Npgsql;

namespace HotelManagement
{
    public partial class ManualCheckInWindow : Window
    {
        public ManualCheckInWindow()
        {
            InitializeComponent();
            LoadClients();
            LoadRooms();
            dpCheckIn.SelectedDate = DateTime.Today;
            dpCheckOut.SelectedDate = DateTime.Today.AddDays(1);
        }

        private void LoadClients()
        {
            try
            {
                string query = "SELECT ID_Client_int, Client_name_str, Phone_int, Mail_str FROM Client ORDER BY Client_name_str";
                DataTable clients = DBConnection.ExecuteQuery(query);
                cmbClient.ItemsSource = clients.DefaultView;
                cmbClient.DisplayMemberPath = "Client_name_str";
                cmbClient.SelectedValuePath = "ID_Client_int";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки клиентов: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadRooms()
        {
            try
            {
                string query = @"SELECT ID_Room_int, Room_number_str FROM Room 
                               WHERE Status = 'Свободен' 
                               ORDER BY Room_number_str";
                DataTable rooms = DBConnection.ExecuteQuery(query);
                cmbRoom.ItemsSource = rooms.DefaultView;
                cmbRoom.DisplayMemberPath = "Room_number_str";
                cmbRoom.SelectedValuePath = "ID_Room_int";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки номеров: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void cmbClient_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cmbClient.SelectedItem is DataRowView selectedClient)
            {
                txtClientPhone.Text = selectedClient["Phone_int"].ToString();
                txtClientEmail.Text = selectedClient["Mail_str"].ToString();
            }
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private void btnSave_Click(object sender, RoutedEventArgs e)
        {
            if (!ValidateForm())
                return;

            try
            {
                string query = @"
                    INSERT INTO ""Order"" 
                        (ID_Client_int, ID_Room_int, Client_name_str, Room_number_str,
                         Check_in_date, Check_out_date, Order_price_int, Status, Created_date)
                    VALUES 
                        (@clientId, @roomId, @clientName, @roomNumber,
                         @checkIn, @checkOut, @price, 'Активен', CURRENT_TIMESTAMP)";

                DataRowView selectedClient = (DataRowView)cmbClient.SelectedItem;
                DataRowView selectedRoom = (DataRowView)cmbRoom.SelectedItem;

                // Получаем цену номера
                string priceQuery = "SELECT Price_per_night FROM Room WHERE ID_Room_int = @roomId";
                decimal pricePerNight = Convert.ToDecimal(DBConnection.ExecuteScalar(priceQuery,
                    new NpgsqlParameter("@roomId", selectedRoom["ID_Room_int"])));

                int nights = (dpCheckOut.SelectedDate.Value - dpCheckIn.SelectedDate.Value).Days;
                decimal totalPrice = pricePerNight * nights;

                int rows = DBConnection.ExecuteNonQuery(query,
                    new NpgsqlParameter("@clientId", selectedClient["ID_Client_int"]),
                    new NpgsqlParameter("@roomId", selectedRoom["ID_Room_int"]),
                    new NpgsqlParameter("@clientName", selectedClient["Client_name_str"]),
                    new NpgsqlParameter("@roomNumber", selectedRoom["Room_number_str"]),
                    new NpgsqlParameter("@checkIn", dpCheckIn.SelectedDate.Value),
                    new NpgsqlParameter("@checkOut", dpCheckOut.SelectedDate.Value),
                    new NpgsqlParameter("@price", totalPrice));

                if (rows > 0)
                {
                    // Обновляем статус номера
                    string updateRoomQuery = "UPDATE Room SET Status = 'Занят' WHERE ID_Room_int = @roomId";
                    DBConnection.ExecuteNonQuery(updateRoomQuery,
                        new NpgsqlParameter("@roomId", selectedRoom["ID_Room_int"]));

                    MessageBox.Show("Гость успешно заселен", "Успех",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                    this.Close();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка заселения: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private bool ValidateForm()
        {
            if (cmbClient.SelectedItem == null)
            {
                MessageBox.Show("Выберите клиента", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                cmbClient.Focus();
                return false;
            }

            if (cmbRoom.SelectedItem == null)
            {
                MessageBox.Show("Выберите номер", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                cmbRoom.Focus();
                return false;
            }

            if (!dpCheckIn.SelectedDate.HasValue)
            {
                MessageBox.Show("Выберите дату заезда", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                dpCheckIn.Focus();
                return false;
            }

            if (!dpCheckOut.SelectedDate.HasValue)
            {
                MessageBox.Show("Выберите дату выезда", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                dpCheckOut.Focus();
                return false;
            }

            if (dpCheckOut.SelectedDate.Value <= dpCheckIn.SelectedDate.Value)
            {
                MessageBox.Show("Дата выезда должна быть позже даты заезда", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                dpCheckOut.Focus();
                return false;
            }

            return true;
        }
    }
}