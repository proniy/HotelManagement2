using System;
using System.Windows;
using System.Windows.Controls;
using System.Data;
using Npgsql;
using System.Collections.Generic;
using System.Linq;

namespace HotelManagement
{
    public partial class BookingManagementWindow : Window
    {
        private int bookingId = 0;
        private bool isEditMode = false;
        private bool isClientMode = false;
        private decimal roomPrice = 0;

        // Списки для хранения данных
        private List<ClientData> clientsList = new List<ClientData>();
        private List<RoomData> roomsList = new List<RoomData>();

        // Классы для хранения данных
        public class ClientData
        {
            public int ID_Client_int { get; set; }
            public string Client_name_str { get; set; }
            public string Phone_int { get; set; }
            public string Mail_str { get; set; }
        }

        public class RoomData
        {
            public int ID_Room_int { get; set; }
            public string Room_number_str { get; set; }
            public string Room_type { get; set; }
            public decimal Price_per_night { get; set; }
            public int Capacity { get; set; }
        }

        public BookingManagementWindow(int bookingId = 0, bool clientMode = false)
        {
            InitializeComponent();
            this.bookingId = bookingId;
            this.isClientMode = clientMode;
            isEditMode = bookingId > 0;

            if (isClientMode)
            {
                cmbClient.Visibility = Visibility.Collapsed;
                if (cmbClientLabel != null) cmbClientLabel.Visibility = Visibility.Collapsed;
                if (clientInfoBorder != null) clientInfoBorder.Visibility = Visibility.Collapsed;
                cmbStatus.Visibility = Visibility.Collapsed;
                if (statusLabel != null) statusLabel.Visibility = Visibility.Collapsed;

                txtTitle.Text = "Новое бронирование";
            }
            else
            {
                txtTitle.Text = isEditMode ? "Редактирование бронирования" : "Новое бронирование";
            }

            LoadData();

            if (isEditMode)
            {
                LoadBookingData();
            }
            else
            {
                if (isClientMode)
                {
                    if (UserSession.CurrentUser?.ClientId != null)
                    {
                        LoadCurrentClient();
                    }
                }

                dpCheckIn.SelectedDate = DateTime.Today;
                dpCheckOut.SelectedDate = DateTime.Today.AddDays(1);
                UpdatePrice();
            }
        }

        private void LoadCurrentClient()
        {
            try
            {
                string query = "SELECT id_client_int, client_name_str, phone_int, mail_str FROM client WHERE id_client_int = @clientId";
                DataTable clientData = DBConnection.ExecuteQuery(query,
                    new NpgsqlParameter("@clientId", UserSession.CurrentUser.ClientId));

                if (clientData.Rows.Count > 0)
                {
                    DataRow row = clientData.Rows[0];

                    ClientData currentClient = new ClientData
                    {
                        ID_Client_int = Convert.ToInt32(row["id_client_int"]),
                        Client_name_str = row["client_name_str"].ToString(),
                        Phone_int = row["phone_int"]?.ToString() ?? "",
                        Mail_str = row["mail_str"]?.ToString() ?? ""
                    };

                    clientsList.Add(currentClient);
                    cmbClient.ItemsSource = clientsList;
                    cmbClient.SelectedItem = currentClient;

                    txtClientPhone.Text = currentClient.Phone_int ?? "";
                    txtClientEmail.Text = currentClient.Mail_str ?? "";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных клиента: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadData()
        {
            try
            {
                if (!isClientMode)
                {
                    string clientsQuery = "SELECT id_client_int, client_name_str, phone_int, mail_str FROM client ORDER BY client_name_str";
                    DataTable clientsTable = DBConnection.ExecuteQuery(clientsQuery);

                    clientsList.Clear();
                    foreach (DataRow row in clientsTable.Rows)
                    {
                        clientsList.Add(new ClientData
                        {
                            ID_Client_int = Convert.ToInt32(row["id_client_int"]),
                            Client_name_str = row["client_name_str"].ToString(),
                            Phone_int = row["phone_int"]?.ToString() ?? "",
                            Mail_str = row["mail_str"]?.ToString() ?? ""
                        });
                    }

                    cmbClient.ItemsSource = clientsList;
                    cmbClient.DisplayMemberPath = "Client_name_str";
                    cmbClient.SelectedValuePath = "ID_Client_int";
                }

                string roomsQuery = "SELECT id_room_int, room_number_str, room_type, price_per_night, capacity FROM room WHERE status = 'Свободен' ORDER BY room_number_str";
                DataTable roomsTable = DBConnection.ExecuteQuery(roomsQuery);

                roomsList.Clear();
                foreach (DataRow row in roomsTable.Rows)
                {
                    roomsList.Add(new RoomData
                    {
                        ID_Room_int = Convert.ToInt32(row["id_room_int"]),
                        Room_number_str = row["room_number_str"].ToString(),
                        Room_type = row["room_type"].ToString(),
                        Price_per_night = row["price_per_night"] != DBNull.Value ? Convert.ToDecimal(row["price_per_night"]) : 0,
                        Capacity = row["capacity"] != DBNull.Value ? Convert.ToInt32(row["capacity"]) : 2
                    });
                }

                cmbRoom.ItemsSource = roomsList;
                cmbRoom.DisplayMemberPath = "Room_number_str";
                cmbRoom.SelectedValuePath = "ID_Room_int";

                Console.WriteLine($"Загружено номеров: {roomsList.Count}");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadBookingData()
        {
            try
            {
                string query = @"
                    SELECT o.*, r.room_number_str, r.price_per_night, r.room_type, r.capacity,
                           c.client_name_str, c.phone_int, c.mail_str
                    FROM orders o
                    JOIN room r ON o.id_room_int = r.id_room_int
                    JOIN client c ON o.id_client_int = c.id_client_int
                    WHERE o.id_order_int = @bookingId";

                DataTable bookingData = DBConnection.ExecuteQuery(query,
                    new NpgsqlParameter("@bookingId", bookingId));

                if (bookingData.Rows.Count > 0)
                {
                    DataRow row = bookingData.Rows[0];

                    if (row["id_client_int"] != DBNull.Value)
                    {
                        int clientId = Convert.ToInt32(row["id_client_int"]);

                        if (!isClientMode && cmbClient != null)
                        {
                            cmbClient.SelectedValue = clientId;
                        }

                        var client = clientsList.FirstOrDefault(c => c.ID_Client_int == clientId);
                        if (client != null)
                        {
                            txtClientPhone.Text = client.Phone_int ?? "";
                            txtClientEmail.Text = client.Mail_str ?? "";
                        }
                    }

                    if (row["id_room_int"] != DBNull.Value)
                    {
                        int roomId = Convert.ToInt32(row["id_room_int"]);
                        if (cmbRoom != null)
                        {
                            cmbRoom.SelectedValue = roomId;
                        }

                        var room = roomsList.FirstOrDefault(r => r.ID_Room_int == roomId);
                        if (room != null)
                        {
                            txtRoomType.Text = room.Room_type ?? "";
                            txtRoomPrice.Text = $"{room.Price_per_night:N0} ₽";
                            txtRoomCapacity.Text = room.Capacity.ToString();
                            roomPrice = room.Price_per_night;
                        }
                    }

                    if (row["check_in_date"] != DBNull.Value)
                        dpCheckIn.SelectedDate = Convert.ToDateTime(row["check_in_date"]);

                    if (row["check_out_date"] != DBNull.Value)
                        dpCheckOut.SelectedDate = Convert.ToDateTime(row["check_out_date"]);

                    if (!isClientMode && cmbStatus != null)
                    {
                        string status = row["status"]?.ToString() ?? "Забронирован";
                        foreach (ComboBoxItem item in cmbStatus.Items)
                        {
                            if (item.Content.ToString() == status)
                            {
                                cmbStatus.SelectedItem = item;
                                break;
                            }
                        }
                    }

                    txtNightPrice.Text = $"{roomPrice:N0} ₽";
                    UpdatePrice();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных бронирования: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void cmbClient_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cmbClient.SelectedItem is ClientData selectedClient)
            {
                txtClientPhone.Text = selectedClient.Phone_int ?? "";
                txtClientEmail.Text = selectedClient.Mail_str ?? "";
            }
            else
            {
                txtClientPhone.Text = "";
                txtClientEmail.Text = "";
            }
        }

        private void cmbRoom_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cmbRoom.SelectedItem is RoomData selectedRoom)
            {
                txtRoomType.Text = selectedRoom.Room_type ?? "";
                txtRoomPrice.Text = $"{selectedRoom.Price_per_night:N0} ₽";
                txtRoomCapacity.Text = selectedRoom.Capacity.ToString();
                roomPrice = selectedRoom.Price_per_night;
                txtNightPrice.Text = $"{roomPrice:N0} ₽";
                UpdatePrice();
            }
            else
            {
                txtRoomType.Text = "";
                txtRoomPrice.Text = "0 ₽";
                txtRoomCapacity.Text = "2";
                roomPrice = 0;
                txtNightPrice.Text = "0 ₽";
                UpdatePrice();
            }
        }

        private void Dates_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdatePrice();
        }

        private void UpdatePrice()
        {
            if (dpCheckIn.SelectedDate.HasValue && dpCheckOut.SelectedDate.HasValue)
            {
                DateTime checkIn = dpCheckIn.SelectedDate.Value;
                DateTime checkOut = dpCheckOut.SelectedDate.Value;

                if (checkOut > checkIn)
                {
                    int nights = (checkOut - checkIn).Days;
                    txtNightsCount.Text = nights.ToString();

                    decimal totalPrice = roomPrice * nights;
                    txtTotalPrice.Text = $"{totalPrice:N0} ₽";
                }
                else
                {
                    txtNightsCount.Text = "0";
                    txtTotalPrice.Text = "0 ₽";
                }
            }
            else
            {
                txtNightsCount.Text = "0";
                txtTotalPrice.Text = "0 ₽";
            }
        }

        private bool ValidateForm()
        {
            if (!isClientMode && (cmbClient == null || cmbClient.SelectedItem == null || cmbClient.SelectedIndex == -1))
            {
                MessageBox.Show("Выберите клиента", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }

            if (cmbRoom == null || cmbRoom.SelectedItem == null || cmbRoom.SelectedIndex == -1)
            {
                MessageBox.Show("Выберите номер", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }

            if (!dpCheckIn.SelectedDate.HasValue || !dpCheckOut.SelectedDate.HasValue)
            {
                MessageBox.Show("Заполните даты заезда и выезда", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }

            if (dpCheckIn.SelectedDate.Value >= dpCheckOut.SelectedDate.Value)
            {
                MessageBox.Show("Дата выезда должна быть позже даты заезда", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }

            if (!CheckRoomAvailability())
            {
                MessageBox.Show("Номер занят на выбранные даты. Пожалуйста, выберите другие даты или другой номер.",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }

            return true;
        }

        private bool CheckRoomAvailability()
        {
            try
            {
                if (cmbRoom.SelectedItem is RoomData selectedRoom && dpCheckIn.SelectedDate.HasValue && dpCheckOut.SelectedDate.HasValue)
                {
                    DateTime checkIn = dpCheckIn.SelectedDate.Value;
                    DateTime checkOut = dpCheckOut.SelectedDate.Value;

                    string query = @"
                        SELECT COUNT(*) 
                        FROM orders 
                        WHERE id_room_int = @roomId 
                        AND status IN ('Забронирован', 'Активен')
                        AND (
                            (check_in_date <= @checkOut AND check_out_date >= @checkIn)
                        )";

                    if (isEditMode)
                    {
                        query += " AND id_order_int != @bookingId";
                    }

                    List<NpgsqlParameter> parameters = new List<NpgsqlParameter>
                    {
                        new NpgsqlParameter("@roomId", selectedRoom.ID_Room_int),
                        new NpgsqlParameter("@checkIn", checkIn),
                        new NpgsqlParameter("@checkOut", checkOut)
                    };

                    if (isEditMode)
                    {
                        parameters.Add(new NpgsqlParameter("@bookingId", bookingId));
                    }

                    object count = DBConnection.ExecuteScalar(query, parameters.ToArray());
                    return Convert.ToInt32(count) == 0;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка проверки доступности: {ex.Message}");
            }

            return false;
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
            this.Close();
        }

        private void btnSave_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Console.WriteLine("=== Начало сохранения бронирования ===");

                if (!ValidateForm())
                {
                    Console.WriteLine("❌ Валидация не пройдена");
                    return;
                }

                int clientId = 0;
                string clientName = "";
                int roomId = 0;
                string roomNumber = "";

                if (isClientMode)
                {
                    if (UserSession.CurrentUser?.ClientId != null)
                    {
                        clientId = UserSession.CurrentUser.ClientId.Value;
                        clientName = UserSession.CurrentUser.Name;
                        Console.WriteLine($"Клиент (из сессии): ID={clientId}, Name={clientName}");
                    }
                    else
                    {
                        MessageBox.Show("Не удалось определить клиента", "Ошибка",
                            MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }
                }
                else if (cmbClient.SelectedItem is ClientData client)
                {
                    clientId = client.ID_Client_int;
                    clientName = client.Client_name_str;
                    Console.WriteLine($"Клиент (выбран): ID={clientId}, Name={clientName}");
                }
                else
                {
                    MessageBox.Show("Выберите клиента", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                if (cmbRoom.SelectedItem is RoomData room)
                {
                    roomId = room.ID_Room_int;
                    roomNumber = room.Room_number_str;
                    Console.WriteLine($"Номер: ID={roomId}, Number={roomNumber}, Type={room.Room_type}");
                }
                else
                {
                    MessageBox.Show("Выберите номер", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                DateTime checkIn = dpCheckIn.SelectedDate.Value;
                DateTime checkOut = dpCheckOut.SelectedDate.Value;
                int nights = (checkOut - checkIn).Days;
                decimal totalPrice = roomPrice * nights;

                Console.WriteLine($"Даты: {checkIn:dd.MM.yyyy} - {checkOut:dd.MM.yyyy}, Ночей: {nights}, Цена: {totalPrice}");

                string status = isClientMode ? "Забронирован" :
                    (cmbStatus.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Забронирован";

                Console.WriteLine($"Статус: {status}");

                if (isEditMode)
                {
                    // Обновление существующего бронирования - ДОБАВЛЕН room_number_str
                    string updateQuery = @"
                        UPDATE orders SET
                            id_client_int = @clientId,
                            client_name_str = @clientName,
                            id_room_int = @roomId,
                            room_number_str = @roomNumber,
                            check_in_date = @checkIn,
                            check_out_date = @checkOut,
                            order_price_int = @totalPrice,
                            status = @status
                        WHERE id_order_int = @bookingId";

                    Console.WriteLine($"Запрос UPDATE: {updateQuery}");

                    var parameters = new NpgsqlParameter[]
                    {
                        new NpgsqlParameter("@clientId", clientId),
                        new NpgsqlParameter("@clientName", clientName),
                        new NpgsqlParameter("@roomId", roomId),
                        new NpgsqlParameter("@roomNumber", roomNumber), // ДОБАВЛЕНО
                        new NpgsqlParameter("@checkIn", checkIn),
                        new NpgsqlParameter("@checkOut", checkOut),
                        new NpgsqlParameter("@totalPrice", totalPrice),
                        new NpgsqlParameter("@status", status),
                        new NpgsqlParameter("@bookingId", bookingId)
                    };

                    int rows = DBConnection.ExecuteNonQuery(updateQuery, parameters);
                    Console.WriteLine($"Результат UPDATE: {rows} строк");

                    if (rows > 0)
                    {
                        MessageBox.Show("Бронирование успешно обновлено", "Успех",
                            MessageBoxButton.OK, MessageBoxImage.Information);
                        this.DialogResult = true;
                        this.Close();
                    }
                    else
                    {
                        MessageBox.Show("Не удалось обновить бронирование.",
                            "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
                else
                {
                    // Создание нового бронирования - ДОБАВЛЕН room_number_str
                    string insertQuery = @"
                        INSERT INTO orders 
                        (id_client_int, client_name_str, id_room_int, room_number_str, check_in_date, check_out_date, 
                         order_price_int, status, created_date)
                        VALUES 
                        (@clientId, @clientName, @roomId, @roomNumber, @checkIn, @checkOut, 
                         @totalPrice, @status, CURRENT_TIMESTAMP)";

                    Console.WriteLine($"Запрос INSERT: {insertQuery}");

                    var parameters = new NpgsqlParameter[]
                    {
                        new NpgsqlParameter("@clientId", clientId),
                        new NpgsqlParameter("@clientName", clientName),
                        new NpgsqlParameter("@roomId", roomId),
                        new NpgsqlParameter("@roomNumber", roomNumber), // ДОБАВЛЕНО
                        new NpgsqlParameter("@checkIn", checkIn),
                        new NpgsqlParameter("@checkOut", checkOut),
                        new NpgsqlParameter("@totalPrice", totalPrice),
                        new NpgsqlParameter("@status", status)
                    };

                    int rows = DBConnection.ExecuteNonQuery(insertQuery, parameters);
                    Console.WriteLine($"Результат INSERT: {rows} строк");

                    if (rows > 0)
                    {
                        string updateRoomQuery = "UPDATE room SET status = 'Занят' WHERE id_room_int = @roomId";
                        Console.WriteLine($"Запрос UPDATE Room: {updateRoomQuery}");

                        int roomRows = DBConnection.ExecuteNonQuery(updateRoomQuery,
                            new NpgsqlParameter("@roomId", roomId));
                        Console.WriteLine($"Результат UPDATE Room: {roomRows} строк");

                        MessageBox.Show($"Бронирование успешно создано!\nНомер комнаты: {roomNumber}",
                            "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                        this.DialogResult = true;
                        this.Close();
                    }
                    else
                    {
                        MessageBox.Show("Не удалось создать бронирование.",
                            "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Исключение при сохранении: {ex.Message}");
                Console.WriteLine($"StackTrace: {ex.StackTrace}");

                if (ex.InnerException != null)
                {
                    Console.WriteLine($"InnerException: {ex.InnerException.Message}");
                }

                MessageBox.Show($"Ошибка сохранения бронирования: {ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}