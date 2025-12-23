using System;
using System.Windows;
using System.Data;

namespace HotelManagement
{
    public partial class RoomCalendarWindow : Window
    {
        private DateTime currentMonth = DateTime.Today;

        public RoomCalendarWindow()
        {
            InitializeComponent();
            LoadCalendar();
        }

        private void LoadCalendar()
        {
            try
            {
                DateTime startDate = new DateTime(currentMonth.Year, currentMonth.Month, 1);
                DateTime endDate = startDate.AddMonths(1).AddDays(-1);

                lblCurrentMonth.Text = currentMonth.ToString("MMMM yyyy");

                string query = @"
                    SELECT 
                        r.Room_number_str as Номер,
                        r.Room_type as Тип,
                        STRING_AGG(
                            CASE 
                                WHEN o.Check_in_date IS NOT NULL THEN 
                                    TO_CHAR(o.Check_in_date, 'DD.MM') || ' - ' || 
                                    TO_CHAR(o.Check_out_date, 'DD.MM') || ' (' || o.Status || ')'
                                ELSE 'Свободен'
                            END, 
                            ', '
                        ) as Занятость_в_месяце
                    FROM Room r
                    LEFT JOIN ""Order"" o ON r.ID_Room_int = o.ID_Room_int 
                        AND o.Status IN ('Забронирован', 'Активен')
                        AND o.Check_out_date >= @startDate
                        AND o.Check_in_date <= @endDate
                    GROUP BY r.Room_number_str, r.Room_type
                    ORDER BY r.Room_number_str";

                DataTable dt = DBConnection.ExecuteQuery(query,
                    new Npgsql.NpgsqlParameter("@startDate", startDate),
                    new Npgsql.NpgsqlParameter("@endDate", endDate));

                dgCalendar.ItemsSource = dt.DefaultView;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки календаря: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnPrevMonth_Click(object sender, RoutedEventArgs e)
        {
            currentMonth = currentMonth.AddMonths(-1);
            LoadCalendar();
        }

        private void btnNextMonth_Click(object sender, RoutedEventArgs e)
        {
            currentMonth = currentMonth.AddMonths(1);
            LoadCalendar();
        }

        private void btnToday_Click(object sender, RoutedEventArgs e)
        {
            currentMonth = DateTime.Today;
            LoadCalendar();
        }
    }
}