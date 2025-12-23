using System;
using System.Windows;
using System.Windows.Controls;
using System.Data;
using Npgsql;

namespace HotelManagement
{
    public partial class QuickCheckOutWindow : Window
    {
        private int currentOrderId = 0;

        public QuickCheckOutWindow()
        {
            InitializeComponent();
            LoadActiveRooms();
        }

        private void LoadActiveRooms()
        {
            try
            {
                string query = @"
                    SELECT DISTINCT r.ID_Room_int, r.Room_number_str
                    FROM Room r
                    JOIN ""Order"" o ON r.ID_Room_int = o.ID_Room_int
                    WHERE o.Status = 'Активен'
                    ORDER BY r.Room_number_str";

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

        private void cmbRoom_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cmbRoom.SelectedItem is DataRowView selectedRoom)
            {
                LoadGuestInfo(Convert.ToInt32(selectedRoom["ID_Room_int"]));
            }
        }

        private void LoadGuestInfo(int roomId)
        {
            try
            {
                string query = @"
                    SELECT o.ID_Order_int, o.Client_name_str, c.Phone_int,
                           o.Check_in_date, o.Check_out_date, o.Order_price_int
                    FROM ""Order"" o
                    JOIN Client c ON o.ID_Client_int = c.ID_Client_int
                    WHERE o.ID_Room_int = @roomId 
                    AND o.Status = 'Активen'
                    LIMIT 1";

                DataTable guestInfo = DBConnection.ExecuteQuery(query,
                    new NpgsqlParameter("@roomId", roomId));

                if (guestInfo.Rows.Count > 0)
                {
                    DataRow row = guestInfo.Rows[0];
                    currentOrderId = Convert.ToInt32(row["ID_Order_int"]);

                    txtGuestName.Text = row["Client_name_str"].ToString();
                    txtGuestPhone.Text = row["Phone_int"].ToString();

                    DateTime checkIn = Convert.ToDateTime(row["Check_in_date"]);
                    DateTime checkOut = Convert.ToDateTime(row["Check_out_date"]);
                    txtDates.Text = $"{checkIn:dd.MM.yyyy} - {checkOut:dd.MM.yyyy}";

                    txtTotalPrice.Text = $"{Convert.ToDecimal(row["Order_price_int"]):N0} ₽";
                }
                else
                {
                    ClearGuestInfo();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки информации: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                ClearGuestInfo();
            }
        }

        private void ClearGuestInfo()
        {
            txtGuestName.Text = "";
            txtGuestPhone.Text = "";
            txtDates.Text = "";
            txtTotalPrice.Text = "";
            currentOrderId = 0;
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private void btnCheckOut_Click(object sender, RoutedEventArgs e)
        {
            if (currentOrderId == 0)
            {
                MessageBox.Show("Выберите номер с активным постояльцем", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            var result = MessageBox.Show("Подтвердить выезд гостя?", "Подтверждение выезда",
                MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    // Обновляем статус заказа
                    string updateOrderQuery = "UPDATE \"Order\" SET Status = 'Завершен' WHERE ID_Order_int = @orderId";
                    int rows = DBConnection.ExecuteNonQuery(updateOrderQuery,
                        new NpgsqlParameter("@orderId", currentOrderId));

                    if (rows > 0)
                    {
                        // Обновляем статус номера
                        if (cmbRoom.SelectedItem is DataRowView selectedRoom)
                        {
                            string updateRoomQuery = "UPDATE Room SET Status = 'Свободен' WHERE ID_Room_int = @roomId";
                            DBConnection.ExecuteNonQuery(updateRoomQuery,
                                new NpgsqlParameter("@roomId", selectedRoom["ID_Room_int"]));
                        }

                        MessageBox.Show("Выезд успешно оформлен", "Успех",
                            MessageBoxButton.OK, MessageBoxImage.Information);
                        this.Close();
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка выезда: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }
    }
}