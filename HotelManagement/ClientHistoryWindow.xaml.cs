using System;
using System.Windows;
using System.Data;
using Npgsql;

namespace HotelManagement
{
    public partial class ClientHistoryWindow : Window
    {
        private int clientId;
        private string clientName;

        public ClientHistoryWindow(int clientId, string clientName)
        {
            InitializeComponent();
            this.clientId = clientId;
            this.clientName = clientName;

            txtClientName.Text = $"История бронирований: {clientName}";
            LoadClientInfo();
            LoadBookingHistory();
        }

        private void LoadClientInfo()
        {
            try
            {
                string query = "SELECT Phone_int, Mail_str FROM Client WHERE ID_Client_int = @clientId";
                DataTable clientInfo = DBConnection.ExecuteQuery(query,
                    new NpgsqlParameter("@clientId", clientId));

                if (clientInfo.Rows.Count > 0)
                {
                    DataRow row = clientInfo.Rows[0];
                    txtClientInfo.Text = $"Телефон: {row["Phone_int"]} | Email: {row["Mail_str"]}";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки информации о клиенте: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadBookingHistory()
        {
            try
            {
                string query = @"
                    SELECT o.*, r.Room_number_str
                    FROM Orders o
                    JOIN Room r ON o.ID_Room_int = r.ID_Room_int
                    WHERE o.ID_Client_int = @clientId
                    ORDER BY o.Created_date DESC";

                DataTable history = DBConnection.ExecuteQuery(query,
                    new NpgsqlParameter("@clientId", clientId));

                dgHistory.ItemsSource = history.DefaultView;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки истории: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}