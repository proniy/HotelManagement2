using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Data;
using Npgsql;
using System.Windows.Media;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Media.Effects;
using System.IO;
using Microsoft.Win32;
using iTextSharp.text;
using iTextSharp.text.pdf;
using System.Text;
using System.Windows.Controls.Primitives;

namespace HotelManagement
{
    public partial class AdminDashboard : Window
    {
        private DispatcherTimer clockTimer;
        private string currentSection = "dashboard";
        private DataGrid currentDataGrid;
        private DateTime currentCalendarMonth = DateTime.Now;
        private List<RoomData> allRooms = new List<RoomData>();

        public AdminDashboard()
        {
            InitializeComponent();
            InitializeDashboard();
        }

        private void InitializeDashboard()
        {
            // Загрузка информации пользователя
            if (UserSession.CurrentUser != null)
            {
                txtAdminName.Text = UserSession.CurrentUser.Name;
            }

            // Настройка таймера для часов
            clockTimer = new DispatcherTimer();
            clockTimer.Interval = TimeSpan.FromSeconds(1);
            clockTimer.Tick += ClockTimer_Tick;
            clockTimer.Start();

            // Загрузка статистики
            LoadStatistics();

            // Показать панель управления по умолчанию
            ShowDashboard();
        }

        private void ClockTimer_Tick(object sender, EventArgs e)
        {
            DateTime now = DateTime.Now;
            txtCurrentTime.Text = now.ToString("HH:mm");
            txtCurrentDate.Text = now.ToString("dd.MM.yyyy");
            txtTodayDate.Text = now.ToString("dd MMMM yyyy");
        }

        private void LoadStatistics()
        {
            try
            {
                string query = @"
                    SELECT 
                        (SELECT COUNT(*) FROM Room WHERE Status = 'Свободен') as FreeRooms,
                        (SELECT COUNT(*) FROM Room) as TotalRooms,
                        (SELECT COUNT(*) FROM Orders WHERE Status = 'Забронирован' 
                         AND Check_in_date <= CURRENT_DATE AND Check_out_date >= CURRENT_DATE) as TodayCheckIns,
                        (SELECT COUNT(*) FROM Orders WHERE Status = 'Активен') as ActiveStays";

                DataTable stats = DBConnection.ExecuteQuery(query);

                if (stats.Rows.Count > 0)
                {
                    DataRow row = stats.Rows[0];
                    int freeRooms = Convert.ToInt32(row["FreeRooms"]);
                    int totalRooms = Convert.ToInt32(row["TotalRooms"]);

                    txtAvailableRooms.Text = $"{freeRooms} из {totalRooms} свободно";
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка загрузки статистики: {ex.Message}");
            }
        }

        #region Навигация по меню

        private void btnDashboard_Click(object sender, RoutedEventArgs e)
        {
            ShowDashboard();
        }

        private void btnRooms_Click(object sender, RoutedEventArgs e)
        {
            ShowRoomsManagement();
        }

        private void btnBookings_Click(object sender, RoutedEventArgs e)
        {
            ShowBookingsManagement();
        }

        private void btnCheckInOut_Click(object sender, RoutedEventArgs e)
        {
            ShowCheckInOutManagement();
        }

        private void btnClients_Click(object sender, RoutedEventArgs e)
        {
            ShowClientsManagement();
        }

        private void btnServices_Click(object sender, RoutedEventArgs e)
        {
            ShowServicesManagement();
        }

        private void btnReports_Click(object sender, RoutedEventArgs e)
        {
            ShowReports();
        }

        private void btnCalendar_Click(object sender, RoutedEventArgs e)
        {
            ShowCalendar();
        }

        private void btnEmployees_Click(object sender, RoutedEventArgs e)
        {
            ShowEmployeesManagement();
        }

        private void btnSettings_Click(object sender, RoutedEventArgs e)
        {
            ShowSettings();
        }

        private void btnAccount_Click(object sender, RoutedEventArgs e)
        {
            ShowUserAccountsManagement();
        }

        private void btnLogout_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show("Вы уверены, что хотите выйти?", "Подтверждение выхода",
                MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                UserSession.CurrentUser = null;
                EnhancedLoginWindow loginWindow = new EnhancedLoginWindow();
                loginWindow.Show();
                this.Close();
            }
        }

        private void txtSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            SearchInCurrentSection(txtSearch.Text);
        }

        #endregion

        #region Панель управления

        private void ShowDashboard()
        {
            currentSection = "dashboard";
            txtPageTitle.Text = "Панель управления";
            contentContainer.Children.Clear();

            ScrollViewer scrollViewer = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
            };

            StackPanel mainPanel = new StackPanel
            {
                Margin = new Thickness(25)
            };

            // Блок статистики
            mainPanel.Children.Add(CreateStatsSection());

            // Быстрые действия
            mainPanel.Children.Add(CreateQuickActionsSection());

            // Последние бронирования
            mainPanel.Children.Add(CreateRecentBookingsSection());

            // Предстоящие заезды
            mainPanel.Children.Add(CreateUpcomingCheckInsSection());

            scrollViewer.Content = mainPanel;
            contentContainer.Children.Add(scrollViewer);
        }

        private UIElement CreateStatsSection()
        {
            Grid statsGrid = new Grid();
            statsGrid.ColumnDefinitions.Add(new ColumnDefinition());
            statsGrid.ColumnDefinitions.Add(new ColumnDefinition());
            statsGrid.ColumnDefinitions.Add(new ColumnDefinition());
            statsGrid.ColumnDefinitions.Add(new ColumnDefinition());
            statsGrid.RowDefinitions.Add(new RowDefinition());
            statsGrid.RowDefinitions.Add(new RowDefinition());

            try
            {
                string query = @"
                    SELECT 
                        (SELECT COUNT(*) FROM Room WHERE Status = 'Свободен') as FreeRooms,
                        (SELECT COUNT(*) FROM Room WHERE Status = 'Занят') as OccupiedRooms,
                        (SELECT COUNT(*) FROM Client) as TotalClients,
                        (SELECT COUNT(*) FROM Orders WHERE Status = 'Забронирован') as ActiveBookings,
                        (SELECT COUNT(*) FROM Orders WHERE Status = 'Активен') as CheckedIn,
                        (SELECT COUNT(*) FROM Employee) as Employees,
                        (SELECT COALESCE(SUM(Order_price_int), 0) FROM Orders 
                         WHERE Created_date >= CURRENT_DATE - INTERVAL '7 days') as WeeklyRevenue,
                        (SELECT COUNT(*) FROM Orders 
                         WHERE Check_in_date = CURRENT_DATE) as TodayCheckIns";

                DataTable stats = DBConnection.ExecuteQuery(query);

                if (stats.Rows.Count > 0)
                {
                    DataRow row = stats.Rows[0];

                    // Свободные номера
                    Border freeRoomsCard = CreateStatCard("Свободные номера",
                        row["FreeRooms"].ToString(), "#48bb78", "🏨");
                    Grid.SetRow(freeRoomsCard, 0);
                    Grid.SetColumn(freeRoomsCard, 0);
                    statsGrid.Children.Add(freeRoomsCard);

                    // Занятые номера
                    Border occupiedRoomsCard = CreateStatCard("Занятые номера",
                        row["OccupiedRooms"].ToString(), "#e53e3e", "🔒");
                    Grid.SetRow(occupiedRoomsCard, 0);
                    Grid.SetColumn(occupiedRoomsCard, 1);
                    statsGrid.Children.Add(occupiedRoomsCard);

                    // Активные бронирования
                    Border bookingsCard = CreateStatCard("Активные брони",
                        row["ActiveBookings"].ToString(), "#ed8936", "📅");
                    Grid.SetRow(bookingsCard, 0);
                    Grid.SetColumn(bookingsCard, 2);
                    statsGrid.Children.Add(bookingsCard);

                    // Заселенные гости
                    Border checkedInCard = CreateStatCard("Заселенные гости",
                        row["CheckedIn"].ToString(), "#9f7aea", "👥");
                    Grid.SetRow(checkedInCard, 0);
                    Grid.SetColumn(checkedInCard, 3);
                    statsGrid.Children.Add(checkedInCard);

                    // Всего клиентов
                    Border clientsCard = CreateStatCard("Всего клиентов",
                        row["TotalClients"].ToString(), "#4299e1", "👤");
                    Grid.SetRow(clientsCard, 1);
                    Grid.SetColumn(clientsCard, 0);
                    statsGrid.Children.Add(clientsCard);

                    // Сотрудники
                    Border employeesCard = CreateStatCard("Сотрудники",
                        row["Employees"].ToString(), "#38b2ac", "👔");
                    Grid.SetRow(employeesCard, 1);
                    Grid.SetColumn(employeesCard, 1);
                    statsGrid.Children.Add(employeesCard);

                    // Выручка за неделю
                    decimal revenue = Convert.ToDecimal(row["WeeklyRevenue"]);
                    Border revenueCard = CreateStatCard("Выручка за неделю",
                        $"{revenue:N0} ₽", "#f56565", "💰");
                    Grid.SetRow(revenueCard, 1);
                    Grid.SetColumn(revenueCard, 2);
                    statsGrid.Children.Add(revenueCard);

                    // Заезды сегодня
                    Border todayCheckInsCard = CreateStatCard("Заезды сегодня",
                        row["TodayCheckIns"].ToString(), "#667eea", "📊");
                    Grid.SetRow(todayCheckInsCard, 1);
                    Grid.SetColumn(todayCheckInsCard, 3);
                    statsGrid.Children.Add(todayCheckInsCard);
                }
            }
            catch (Exception ex)
            {
                statsGrid.Children.Add(new TextBlock
                {
                    Text = $"Ошибка загрузки статистики: {ex.Message}",
                    Foreground = Brushes.Red,
                    Margin = new Thickness(10, 10, 10, 10)
                });
            }

            return statsGrid;
        }

        private Border CreateStatCard(string title, string value, string color, string icon)
        {
            Border card = new Border
            {
                Background = Brushes.White,
                CornerRadius = new CornerRadius(12),
                Margin = new Thickness(5),
                Padding = new Thickness(20),
                Effect = new DropShadowEffect
                {
                    BlurRadius = 15,
                    ShadowDepth = 2,
                    Color = Colors.Black,
                    Opacity = 0.1
                }
            };

            StackPanel panel = new StackPanel();

            // Верхняя строка с иконкой и заголовком
            StackPanel headerPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(0, 0, 0, 10)
            };

            Border iconBorder = new Border
            {
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color)),
                Width = 40,
                Height = 40,
                CornerRadius = new CornerRadius(10),
                Margin = new Thickness(0, 0, 15, 0)
            };

            TextBlock iconText = new TextBlock
            {
                Text = icon,
                FontSize = 18,
                Foreground = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };

            iconBorder.Child = iconText;
            headerPanel.Children.Add(iconBorder);

            TextBlock titleText = new TextBlock
            {
                Text = title,
                FontSize = 14,
                Foreground = Brushes.Gray,
                VerticalAlignment = VerticalAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                Width = 120
            };
            headerPanel.Children.Add(titleText);

            panel.Children.Add(headerPanel);

            // Значение
            TextBlock valueText = new TextBlock
            {
                Text = value,
                FontSize = 20,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color)),
                TextWrapping = TextWrapping.Wrap
            };
            panel.Children.Add(valueText);

            card.Child = panel;
            return card;
        }

        private UIElement CreateQuickActionsSection()
        {
            Border section = new Border
            {
                Background = Brushes.White,
                CornerRadius = new CornerRadius(12),
                Margin = new Thickness(0, 20, 0, 0),
                Padding = new Thickness(20),
                Effect = new DropShadowEffect
                {
                    BlurRadius = 15,
                    ShadowDepth = 2,
                    Color = Colors.Black,
                    Opacity = 0.1
                }
            };

            StackPanel panel = new StackPanel();

            TextBlock sectionTitle = new TextBlock
            {
                Text = "Быстрые действия",
                FontSize = 18,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 15)
            };
            panel.Children.Add(sectionTitle);

            WrapPanel actionsPanel = new WrapPanel
            {
                Orientation = Orientation.Horizontal
            };

            // Кнопки быстрых действий
            var quickActions = new[]
            {
                new { Title = "Добавить номер", Icon = "🏨", Color = "#48bb78", Action = new Action(() => AddNewRoom()) },
                new { Title = "Новое бронирование", Icon = "📅", Color = "#4299e1", Action = new Action(() => CreateNewBooking()) },
                new { Title = "Заселить гостя", Icon = "🔑", Color = "#ed8936", Action = new Action(() => CheckInGuest()) },
                new { Title = "Добавить клиента", Icon = "👤", Color = "#9f7aea", Action = new Action(() => AddNewClient()) },
                new { Title = "Создать отчет", Icon = "📈", Color = "#f56565", Action = new Action(() => ShowReports()) },
                new { Title = "Просмотреть календарь", Icon = "📅", Color = "#667eea", Action = new Action(() => ShowCalendar()) }
            };

            foreach (var action in quickActions)
            {
                Button actionButton = CreateQuickActionButton(action.Title, action.Icon, action.Color, action.Action);
                actionsPanel.Children.Add(actionButton);
            }

            panel.Children.Add(actionsPanel);
            section.Child = panel;
            return section;
        }

        private Button CreateQuickActionButton(string title, string icon, string color, Action action)
        {
            Button button = new Button
            {
                Style = (Style)FindResource("ActionButton"),
                Margin = new Thickness(5),
                Width = 180,
                Height = 60,
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color)),
                Tag = action
            };

            StackPanel contentPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center
            };

            TextBlock iconText = new TextBlock
            {
                Text = icon,
                FontSize = 20,
                Margin = new Thickness(0, 0, 10, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            contentPanel.Children.Add(iconText);

            TextBlock titleText = new TextBlock
            {
                Text = title,
                FontSize = 12,
                TextWrapping = TextWrapping.Wrap,
                Width = 120,
                VerticalAlignment = VerticalAlignment.Center
            };
            contentPanel.Children.Add(titleText);

            button.Content = contentPanel;
            button.Click += (s, e) => action.Invoke();

            return button;
        }

        private UIElement CreateRecentBookingsSection()
        {
            Border section = new Border
            {
                Background = Brushes.White,
                CornerRadius = new CornerRadius(12),
                Margin = new Thickness(0, 20, 0, 0),
                Padding = new Thickness(20),
                Effect = new DropShadowEffect
                {
                    BlurRadius = 15,
                    ShadowDepth = 2,
                    Color = Colors.Black,
                    Opacity = 0.1
                }
            };

            StackPanel panel = new StackPanel();

            StackPanel headerPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal
            };

            TextBlock sectionTitle = new TextBlock
            {
                Text = "Последние бронирования",
                FontSize = 18,
                FontWeight = FontWeights.Bold
            };
            headerPanel.Children.Add(sectionTitle);

            Button viewAllButton = new Button
            {
                Content = "Показать все",
                Style = (Style)FindResource("ActionButton"),
                Margin = new Thickness(15, 0, 0, 0),
                Background = Brushes.Transparent,
                Foreground = Brushes.Blue,
                BorderBrush = Brushes.Blue,
                BorderThickness = new Thickness(1),
                Width = 100,
                Height = 30
            };
            viewAllButton.Click += (s, e) => ShowBookingsManagement();
            headerPanel.Children.Add(viewAllButton);

            panel.Children.Add(headerPanel);

            try
            {
                string query = @"
                    SELECT o.ID_Order_int as ID, 
                           o.Client_name_str as Клиент, 
                           r.Room_number_str as Номер, 
                           TO_CHAR(o.Check_in_date, 'DD.MM.YYYY') as Заезд,
                           TO_CHAR(o.Check_out_date, 'DD.MM.YYYY') as Выезд,
                           o.Order_price_int as Сумма,
                           o.Status as Статус,
                           TO_CHAR(o.Created_date, 'DD.MM.YYYY HH24:MI') as Создано
                    FROM Orders o
                    JOIN Room r ON o.ID_Room_int = r.ID_Room_int
                    ORDER BY o.Created_date DESC
                    LIMIT 10";

                DataTable bookings = DBConnection.ExecuteQuery(query);

                DataGrid dataGrid = new DataGrid
                {
                    ItemsSource = bookings.DefaultView,
                    AutoGenerateColumns = true,
                    CanUserAddRows = false,
                    CanUserDeleteRows = false,
                    IsReadOnly = true,
                    Margin = new Thickness(0, 15, 0, 0),
                    MaxHeight = 300,
                    FontSize = 12
                };

                panel.Children.Add(dataGrid);
            }
            catch (Exception ex)
            {
                panel.Children.Add(new TextBlock
                {
                    Text = $"Ошибка загрузки бронирований: {ex.Message}",
                    Foreground = Brushes.Red,
                    Margin = new Thickness(0, 15, 0, 0)
                });
            }

            section.Child = panel;
            return section;
        }

        private UIElement CreateUpcomingCheckInsSection()
        {
            Border section = new Border
            {
                Background = Brushes.White,
                CornerRadius = new CornerRadius(12),
                Margin = new Thickness(0, 20, 0, 0),
                Padding = new Thickness(20),
                Effect = new DropShadowEffect
                {
                    BlurRadius = 15,
                    ShadowDepth = 2,
                    Color = Colors.Black,
                    Opacity = 0.1
                }
            };

            StackPanel panel = new StackPanel();

            TextBlock sectionTitle = new TextBlock
            {
                Text = "Предстоящие заезды (сегодня)",
                FontSize = 18,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 15)
            };
            panel.Children.Add(sectionTitle);

            try
            {
                string query = @"
                    SELECT o.ID_Order_int, o.Client_name_str, r.Room_number_str, 
                           o.Check_in_date, o.Check_out_date, c.Phone_int,
                           o.Order_price_int, o.Status
                    FROM Orders o
                    JOIN Room r ON o.ID_Room_int = r.ID_Room_int
                    JOIN Client c ON o.ID_Client_int = c.ID_Client_int
                    WHERE o.Check_in_date = CURRENT_DATE
                    AND o.Status = 'Забронирован'
                    ORDER BY o.Check_in_date";

                DataTable checkIns = DBConnection.ExecuteQuery(query);

                if (checkIns.Rows.Count > 0)
                {
                    foreach (DataRow row in checkIns.Rows)
                    {
                        Border checkInCard = CreateCheckInCard(row);
                        panel.Children.Add(checkInCard);
                    }
                }
                else
                {
                    panel.Children.Add(new TextBlock
                    {
                        Text = "Нет предстоящих заездов на сегодня",
                        FontStyle = FontStyles.Italic,
                        Foreground = Brushes.Gray,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        Margin = new Thickness(0, 20, 0, 20)
                    });
                }
            }
            catch (Exception ex)
            {
                panel.Children.Add(new TextBlock
                {
                    Text = $"Ошибка загрузки заездов: {ex.Message}",
                    Foreground = Brushes.Red,
                    Margin = new Thickness(0, 15, 0, 0)
                });
            }

            section.Child = panel;
            return section;
        }

        private Border CreateCheckInCard(DataRow row)
        {
            Border card = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(240, 249, 235)),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(15),
                Margin = new Thickness(0, 0, 0, 10)
            };

            Grid grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            // Информация
            StackPanel infoPanel = new StackPanel
            {
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(infoPanel, 0);

            TextBlock clientName = new TextBlock
            {
                Text = row["Client_name_str"].ToString(),
                FontWeight = FontWeights.Bold,
                FontSize = 14
            };
            infoPanel.Children.Add(clientName);

            StackPanel detailsPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(0, 5, 0, 0)
            };

            TextBlock roomInfo = new TextBlock
            {
                Text = $"Номер: {row["Room_number_str"]}",
                FontSize = 12,
                Foreground = Brushes.Gray,
                Margin = new Thickness(0, 0, 15, 0)
            };
            detailsPanel.Children.Add(roomInfo);

            TextBlock dates = new TextBlock
            {
                Text = $"{Convert.ToDateTime(row["Check_in_date"]):dd.MM} - {Convert.ToDateTime(row["Check_out_date"]):dd.MM}",
                FontSize = 12,
                Foreground = Brushes.Gray
            };
            detailsPanel.Children.Add(dates);

            infoPanel.Children.Add(detailsPanel);
            grid.Children.Add(infoPanel);

            // Кнопка заселения
            Button checkInButton = new Button
            {
                Content = "Заселить",
                Style = (Style)FindResource("ActionButton"),
                Width = 80,
                Height = 30,
                Tag = row["ID_Order_int"],
                VerticalAlignment = VerticalAlignment.Center
            };
            checkInButton.Click += (s, e) =>
            {
                int orderId = Convert.ToInt32(((Button)s).Tag);
                ProcessCheckIn(orderId);
            };
            Grid.SetColumn(checkInButton, 1);
            grid.Children.Add(checkInButton);

            card.Child = grid;
            return card;
        }

        private void ProcessCheckIn(int orderId)
        {
            try
            {
                string query = "UPDATE Orders SET Status = 'Активен' WHERE ID_Order_int = @orderId";
                int rows = DBConnection.ExecuteNonQuery(query,
                    new NpgsqlParameter("@orderId", orderId));

                if (rows > 0)
                {
                    MessageBox.Show("Гость успешно заселен", "Успех",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                    ShowDashboard(); // Обновляем панель
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка заселения: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        #endregion

        #region Управление номерами

        private void ShowRoomsManagement()
        {
            currentSection = "rooms";
            txtPageTitle.Text = "Управление номерами";
            contentContainer.Children.Clear();

            Grid grid = new Grid();
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            // Панель управления
            Border controlPanel = new Border
            {
                Background = Brushes.White,
                Margin = new Thickness(25, 25, 25, 15),
                Padding = new Thickness(20),
                CornerRadius = new CornerRadius(12),
                Effect = new DropShadowEffect
                {
                    BlurRadius = 15,
                    ShadowDepth = 2,
                    Color = Colors.Black,
                    Opacity = 0.1
                }
            };

            StackPanel controlStack = new StackPanel
            {
                Orientation = Orientation.Horizontal
            };

            Button addRoomButton = CreateActionButton("➕ Добавить номер", "#48bb78", 150, AddNewRoom);
            controlStack.Children.Add(addRoomButton);

            Button editRoomButton = CreateActionButton("✏️ Редактировать", "#ed8936", 120, EditSelectedRoom);
            controlStack.Children.Add(editRoomButton);

            Button deleteRoomButton = CreateActionButton("🗑️ Удалить", "#e53e3e", 100, DeleteSelectedRoom);
            controlStack.Children.Add(deleteRoomButton);

            controlPanel.Child = controlStack;
            Grid.SetRow(controlPanel, 0);
            grid.Children.Add(controlPanel);

            // Таблица номеров
            Border tableBorder = new Border
            {
                Background = Brushes.White,
                Margin = new Thickness(25, 0, 25, 25),
                CornerRadius = new CornerRadius(12),
                Effect = new DropShadowEffect
                {
                    BlurRadius = 15,
                    ShadowDepth = 2,
                    Color = Colors.Black,
                    Opacity = 0.1
                }
            };

            DataGrid roomsGrid = new DataGrid
            {
                Style = (Style)FindResource("CustomDataGridStyle"),
                Margin = new Thickness(1),
                AutoGenerateColumns = false,
                SelectionMode = DataGridSelectionMode.Single,
                IsReadOnly = true
            };

            // Настраиваем колонки
            roomsGrid.Columns.Add(new DataGridTextColumn
            {
                Header = "ID",
                Binding = new System.Windows.Data.Binding("[ID_Room_int]"),
                Width = 60
            });

            roomsGrid.Columns.Add(new DataGridTextColumn
            {
                Header = "Номер",
                Binding = new System.Windows.Data.Binding("[Room_number_str]"),
                Width = 80
            });

            roomsGrid.Columns.Add(new DataGridTextColumn
            {
                Header = "Тип",
                Binding = new System.Windows.Data.Binding("[Room_type]"),
                Width = 100
            });

            roomsGrid.Columns.Add(new DataGridTextColumn
            {
                Header = "Цена/ночь",
                Binding = new System.Windows.Data.Binding("[Price_per_night]"),
                Width = 100
            });

            roomsGrid.Columns.Add(new DataGridTextColumn
            {
                Header = "Вместимость",
                Binding = new System.Windows.Data.Binding("[Capacity]"),
                Width = 90
            });

            roomsGrid.Columns.Add(new DataGridTextColumn
            {
                Header = "Статус",
                Binding = new System.Windows.Data.Binding("[Status]"),
                Width = 100
            });

            roomsGrid.Columns.Add(new DataGridTextColumn
            {
                Header = "Описание",
                Binding = new System.Windows.Data.Binding("[Description]"),
                Width = 200
            });

            // Загрузка данных
            try
            {
                string query = @"
                    SELECT r.*, 
                           CASE 
                               WHEN EXISTS (
                                   SELECT 1 FROM Orders o 
                                   WHERE o.ID_Room_int = r.ID_Room_int 
                                   AND o.Status IN ('Забронирован', 'Активен')
                                   AND CURRENT_DATE BETWEEN o.Check_in_date AND o.Check_out_date
                               ) THEN 'Занят'
                               ELSE 'Свободен'
                           END as Status
                    FROM Room r
                    ORDER BY r.Room_number_str";

                DataTable rooms = DBConnection.ExecuteQuery(query);
                roomsGrid.ItemsSource = rooms.DefaultView;
                currentDataGrid = roomsGrid;
            }
            catch (Exception ex)
            {
                roomsGrid.ItemsSource = null;
                roomsGrid.Visibility = Visibility.Collapsed;

                TextBlock errorText = new TextBlock
                {
                    Text = $"Ошибка загрузки номеров: {ex.Message}",
                    Foreground = Brushes.Red,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(20)
                };
                tableBorder.Child = errorText;
            }

            tableBorder.Child = roomsGrid;
            Grid.SetRow(tableBorder, 1);
            grid.Children.Add(tableBorder);

            contentContainer.Children.Add(grid);
        }

        private Button CreateActionButton(string text, string color, int width, Action action)
        {
            Button button = new Button
            {
                Content = text,
                Style = (Style)FindResource("ActionButton"),
                Margin = new Thickness(0, 0, 10, 0),
                Width = width,
                Height = 35,
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color))
            };
            button.Click += (s, e) => action();
            return button;
        }

        private void AddNewRoom()
        {
            RoomManagementWindow roomWindow = new RoomManagementWindow();
            if (roomWindow.ShowDialog() == true)
            {
                ShowRoomsManagement();
            }
        }

        private void EditSelectedRoom()
        {
            if (currentDataGrid?.SelectedItem != null)
            {
                DataRowView row = (DataRowView)currentDataGrid.SelectedItem;
                int roomId = Convert.ToInt32(row["ID_Room_int"]);

                RoomManagementWindow roomWindow = new RoomManagementWindow(roomId);
                if (roomWindow.ShowDialog() == true)
                {
                    ShowRoomsManagement();
                }
            }
            else
            {
                MessageBox.Show("Выберите номер для редактирования", "Информация",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void DeleteSelectedRoom()
        {
            if (currentDataGrid?.SelectedItem != null)
            {
                DataRowView row = (DataRowView)currentDataGrid.SelectedItem;
                int roomId = Convert.ToInt32(row["ID_Room_int"]);
                string roomNumber = row["Room_number_str"].ToString();

                var result = MessageBox.Show($"Вы уверены, что хотите удалить номер {roomNumber}?",
                    "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Warning);

                if (result == MessageBoxResult.Yes)
                {
                    try
                    {
                        // Проверяем, есть ли активные бронирования на этот номер
                        string checkQuery = @"
                            SELECT COUNT(*) FROM Orders 
                            WHERE ID_Room_int = @roomId 
                            AND Status IN ('Забронирован', 'Активен')";

                        object count = DBConnection.ExecuteScalar(checkQuery,
                            new NpgsqlParameter("@roomId", roomId));

                        if (Convert.ToInt32(count) > 0)
                        {
                            MessageBox.Show("Нельзя удалить номер с активными бронированиями", "Ошибка",
                                MessageBoxButton.OK, MessageBoxImage.Error);
                            return;
                        }

                        string deleteQuery = "DELETE FROM Room WHERE ID_Room_int = @roomId";
                        int rows = DBConnection.ExecuteNonQuery(deleteQuery,
                            new NpgsqlParameter("@roomId", roomId));

                        if (rows > 0)
                        {
                            MessageBox.Show("Номер успешно удален", "Успех",
                                MessageBoxButton.OK, MessageBoxImage.Information);
                            ShowRoomsManagement();
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Ошибка удаления: {ex.Message}", "Ошибка",
                            MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            else
            {
                MessageBox.Show("Выберите номер для удаления", "Информация",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        #endregion

        #region Управление бронированиями

        private void ShowBookingsManagement()
        {
            currentSection = "bookings";
            txtPageTitle.Text = "Управление бронированиями";
            contentContainer.Children.Clear();

            Grid grid = new Grid();
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            // Панель управления
            Border controlPanel = CreateBookingsControlPanel();
            Grid.SetRow(controlPanel, 0);
            grid.Children.Add(controlPanel);

            // Таблица бронирований
            Border tableBorder = new Border
            {
                Background = Brushes.White,
                Margin = new Thickness(25, 0, 25, 25),
                CornerRadius = new CornerRadius(12),
                Effect = new DropShadowEffect
                {
                    BlurRadius = 15,
                    ShadowDepth = 2,
                    Color = Colors.Black,
                    Opacity = 0.1
                }
            };

            DataGrid bookingsGrid = new DataGrid
            {
                Style = (Style)FindResource("CustomDataGridStyle"),
                Margin = new Thickness(1),
                AutoGenerateColumns = false,
                SelectionMode = DataGridSelectionMode.Single,
                IsReadOnly = true
            };

            // Настраиваем колонки
            bookingsGrid.Columns.Add(new DataGridTextColumn
            {
                Header = "ID",
                Binding = new System.Windows.Data.Binding("[ID_Order_int]"),
                Width = 60
            });

            bookingsGrid.Columns.Add(new DataGridTextColumn
            {
                Header = "Клиент",
                Binding = new System.Windows.Data.Binding("[Client_name_str]"),
                Width = 150
            });

            bookingsGrid.Columns.Add(new DataGridTextColumn
            {
                Header = "Номер",
                Binding = new System.Windows.Data.Binding("[Room_number_str]"),
                Width = 80
            });

            bookingsGrid.Columns.Add(new DataGridTextColumn
            {
                Header = "Заезд",
                Binding = new System.Windows.Data.Binding("[Check_in_date]"),
                Width = 100
            });

            bookingsGrid.Columns.Add(new DataGridTextColumn
            {
                Header = "Выезд",
                Binding = new System.Windows.Data.Binding("[Check_out_date]"),
                Width = 100
            });

            bookingsGrid.Columns.Add(new DataGridTextColumn
            {
                Header = "Сумма",
                Binding = new System.Windows.Data.Binding("[Order_price_int]"),
                Width = 100
            });

            bookingsGrid.Columns.Add(new DataGridTextColumn
            {
                Header = "Статус",
                Binding = new System.Windows.Data.Binding("[Status]"),
                Width = 100
            });

            // Загрузка данных
            try
            {
                // ИЗМЕНЕНО: table name from Order to Orders
                string query = @"
            SELECT o.*, r.Room_number_str
            FROM Orders o
            JOIN Room r ON o.ID_Room_int = r.ID_Room_int
            ORDER BY o.Created_date DESC";

                DataTable bookings = DBConnection.ExecuteQuery(query);
                bookingsGrid.ItemsSource = bookings.DefaultView;
                currentDataGrid = bookingsGrid;
            }
            catch (Exception ex)
            {
                bookingsGrid.ItemsSource = null;
                bookingsGrid.Visibility = Visibility.Collapsed;

                TextBlock errorText = new TextBlock
                {
                    Text = $"Ошибка загрузки бронирований: {ex.Message}",
                    Foreground = Brushes.Red,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(20)
                };
                tableBorder.Child = errorText;
            }

            tableBorder.Child = bookingsGrid;
            Grid.SetRow(tableBorder, 1);
            grid.Children.Add(tableBorder);

            contentContainer.Children.Add(grid);
        }

        private void CreateNewBooking()
        {
            BookingManagementWindow bookingWindow = new BookingManagementWindow();
            if (bookingWindow.ShowDialog() == true)
            {
                ShowBookingsManagement();
            }
        }

        private void EditSelectedBooking()
        {
            if (currentDataGrid?.SelectedItem != null)
            {
                DataRowView row = (DataRowView)currentDataGrid.SelectedItem;
                int bookingId = Convert.ToInt32(row["ID_Order_int"]);

                BookingManagementWindow bookingWindow = new BookingManagementWindow(bookingId);
                if (bookingWindow.ShowDialog() == true)
                {
                    ShowBookingsManagement();
                }
            }
            else
            {
                MessageBox.Show("Выберите бронирование для редактирования", "Информация",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
        private Border CreateBookingsControlPanel()
        {
            Border controlPanel = new Border
            {
                Background = Brushes.White,
                Margin = new Thickness(25, 25, 25, 15),
                Padding = new Thickness(20),
                CornerRadius = new CornerRadius(12),
                Effect = new DropShadowEffect
                {
                    BlurRadius = 15,
                    ShadowDepth = 2,
                    Color = Colors.Black,
                    Opacity = 0.1
                }
            };

            StackPanel mainStack = new StackPanel();

            // Фильтры
            StackPanel filterPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(0, 0, 0, 15)
            };

            // Фильтр по статусу
            TextBlock statusLabel = new TextBlock
            {
                Text = "Статус:",
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 10, 0)
            };
            filterPanel.Children.Add(statusLabel);

            ComboBox statusCombo = new ComboBox
            {
                Width = 150,
                Margin = new Thickness(0, 0, 20, 0)
            };
            statusCombo.Items.Add("Все статусы");
            statusCombo.Items.Add("Забронирован");
            statusCombo.Items.Add("Активен");
            statusCombo.Items.Add("Завершен");
            statusCombo.Items.Add("Отменен");
            statusCombo.SelectedIndex = 0;
            filterPanel.Children.Add(statusCombo);

            // Фильтр по дате
            TextBlock dateLabel = new TextBlock
            {
                Text = "Дата заезда:",
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 10, 0)
            };
            filterPanel.Children.Add(dateLabel);

            DatePicker datePicker = new DatePicker
            {
                Width = 150,
                SelectedDate = DateTime.Today
            };
            filterPanel.Children.Add(datePicker);

            Button filterButton = CreateActionButton("🔍 Применить", "#667eea", 120, () => ApplyBookingsFilter(statusCombo, datePicker));
            filterButton.Margin = new Thickness(10, 0, 0, 0);
            filterPanel.Children.Add(filterButton);

            mainStack.Children.Add(filterPanel);

            // Кнопки действий
            StackPanel actionPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal
            };

            Button newBookingButton = CreateActionButton("➕ Новое бронирование", "#48bb78", 160, CreateNewBooking);
            actionPanel.Children.Add(newBookingButton);

            Button editBookingButton = CreateActionButton("✏️ Редактировать", "#ed8936", 130, EditSelectedBooking);
            actionPanel.Children.Add(editBookingButton);

            Button cancelBookingButton = CreateActionButton("❌ Отменить", "#e53e3e", 100, CancelSelectedBooking);
            actionPanel.Children.Add(cancelBookingButton);

            mainStack.Children.Add(actionPanel);
            controlPanel.Child = mainStack;

            return controlPanel;
        }

        private void ApplyBookingsFilter(ComboBox statusCombo, DatePicker datePicker)
        {
            string status = statusCombo.SelectedItem?.ToString();
            DateTime? selectedDate = datePicker.SelectedDate;

            if (currentDataGrid != null && currentDataGrid.ItemsSource != null)
            {
                DataView dataView = (DataView)currentDataGrid.ItemsSource;

                string filter = "";

                if (status != "Все статусы" && !string.IsNullOrEmpty(status))
                {
                    filter = $"Status = '{status}'";
                }

                if (selectedDate.HasValue)
                {
                    string dateFilter = $"Check_in_date = '{selectedDate.Value:yyyy-MM-dd}'";
                    filter = string.IsNullOrEmpty(filter) ? dateFilter : $"{filter} AND {dateFilter}";
                }

                dataView.RowFilter = filter;
            }
        }

        private void CancelSelectedBooking()
        {
            if (currentDataGrid?.SelectedItem != null)
            {
                DataRowView row = (DataRowView)currentDataGrid.SelectedItem;
                int bookingId = Convert.ToInt32(row["ID_Order_int"]);
                string status = row["Status"].ToString();

                if (status == "Завершен" || status == "Отменен")
                {
                    MessageBox.Show("Нельзя отменить завершенное или уже отмененное бронирование", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                var result = MessageBox.Show("Вы уверены, что хотите отменить бронирование?",
                    "Подтверждение отмены", MessageBoxButton.YesNo, MessageBoxImage.Warning);

                if (result == MessageBoxResult.Yes)
                {
                    try
                    {
                        // ИЗМЕНЕНО: table name from Order to Orders
                        string query = "UPDATE Orders SET Status = 'Отменен' WHERE ID_Order_int = @bookingId";
                        int rows = DBConnection.ExecuteNonQuery(query,
                            new NpgsqlParameter("@bookingId", bookingId));

                        if (rows > 0)
                        {
                            // Обновляем статус номера на "Свободен"
                            int roomId = Convert.ToInt32(row["ID_Room_int"]);
                            string updateRoomQuery = "UPDATE Room SET Status = 'Свободен' WHERE ID_Room_int = @roomId";
                            DBConnection.ExecuteNonQuery(updateRoomQuery,
                                new NpgsqlParameter("@roomId", roomId));

                            MessageBox.Show("Бронирование отменено", "Успех",
                                MessageBoxButton.OK, MessageBoxImage.Information);
                            ShowBookingsManagement();
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Ошибка отмены: {ex.Message}", "Ошибка",
                            MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            else
            {
                MessageBox.Show("Выберите бронирование для отмены", "Информация",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        #endregion


        #region Заселение/Выезд

        private void ShowCheckInOutManagement()
        {
            currentSection = "checkinout";
            txtPageTitle.Text = "Управление заселением и выездом";
            contentContainer.Children.Clear();

            Grid grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            // Общая панель управления
            Border controlPanel = new Border
            {
                Background = Brushes.White,
                Margin = new Thickness(25, 25, 25, 15),
                Padding = new Thickness(20),
                CornerRadius = new CornerRadius(12),
                Effect = new DropShadowEffect
                {
                    BlurRadius = 15,
                    ShadowDepth = 2,
                    Color = Colors.Black,
                    Opacity = 0.1
                }
            };
            Grid.SetRow(controlPanel, 0);
            Grid.SetColumnSpan(controlPanel, 2);
            grid.Children.Add(controlPanel);

            StackPanel controlStack = new StackPanel
            {
                Orientation = Orientation.Horizontal
            };

            Button manualCheckInButton = CreateActionButton("🔑 Ручное заселение", "#48bb78", 150, ManualCheckIn);
            controlStack.Children.Add(manualCheckInButton);

            Button quickCheckOutButton = CreateActionButton("🚪 Быстрый выезд", "#ed8936", 130, QuickCheckOut);
            controlStack.Children.Add(quickCheckOutButton);

            controlPanel.Child = controlStack;

            // Панель заселения
            Border checkInPanel = CreateCheckInPanel();
            Grid.SetRow(checkInPanel, 1);
            Grid.SetColumn(checkInPanel, 0);
            grid.Children.Add(checkInPanel);

            // Панель выезда
            Border checkOutPanel = CreateCheckOutPanel();
            Grid.SetRow(checkOutPanel, 1);
            Grid.SetColumn(checkOutPanel, 1);
            grid.Children.Add(checkOutPanel);

            contentContainer.Children.Add(grid);
        }

        private Border CreateCheckInPanel()
        {
            Border panel = new Border
            {
                Background = Brushes.White,
                Margin = new Thickness(25, 0, 12, 25),
                CornerRadius = new CornerRadius(12),
                Effect = new DropShadowEffect
                {
                    BlurRadius = 15,
                    ShadowDepth = 2,
                    Color = Colors.Black,
                    Opacity = 0.1
                }
            };

            StackPanel stack = new StackPanel();

            TextBlock title = new TextBlock
            {
                Text = "Ожидающие заселения",
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(20, 20, 20, 15),
                Foreground = new SolidColorBrush(Color.FromRgb(72, 187, 120))
            };
            stack.Children.Add(title);

            try
            {
                string query = @"
                    SELECT o.ID_Order_int, o.Client_name_str, r.Room_number_str, 
                           o.Check_in_date, o.Check_out_date, c.Phone_int,
                           o.Order_price_int
                    FROM Orders o
                    JOIN Room r ON o.ID_Room_int = r.ID_Room_int
                    JOIN Client c ON o.ID_Client_int = c.ID_Client_int
                    WHERE o.Status = 'Забронирован'
                    AND o.Check_in_date <= CURRENT_DATE
                    ORDER BY o.Check_in_date
                    LIMIT 10";

                DataTable pendingCheckIns = DBConnection.ExecuteQuery(query);

                if (pendingCheckIns.Rows.Count > 0)
                {
                    foreach (DataRow row in pendingCheckIns.Rows)
                    {
                        Border card = CreateCheckInOutCard(row, true);
                        stack.Children.Add(card);
                    }
                }
                else
                {
                    stack.Children.Add(new TextBlock
                    {
                        Text = "Нет ожидающих заселения",
                        FontStyle = FontStyles.Italic,
                        Foreground = Brushes.Gray,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        Margin = new Thickness(0, 20, 0, 20)
                    });
                }
            }
            catch (Exception ex)
            {
                stack.Children.Add(new TextBlock
                {
                    Text = $"Ошибка: {ex.Message}",
                    Foreground = Brushes.Red,
                    Margin = new Thickness(20)
                });
            }

            panel.Child = stack;
            return panel;
        }

        private Border CreateCheckOutPanel()
        {
            Border panel = new Border
            {
                Background = Brushes.White,
                Margin = new Thickness(12, 0, 25, 25),
                CornerRadius = new CornerRadius(12),
                Effect = new DropShadowEffect
                {
                    BlurRadius = 15,
                    ShadowDepth = 2,
                    Color = Colors.Black,
                    Opacity = 0.1
                }
            };

            StackPanel stack = new StackPanel();

            TextBlock title = new TextBlock
            {
                Text = "Текущие постояльцы",
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(20, 20, 20, 15),
                Foreground = new SolidColorBrush(Color.FromRgb(229, 62, 62))
            };
            stack.Children.Add(title);

            try
            {
                string query = @"
                    SELECT o.ID_Order_int, o.Client_name_str, r.Room_number_str, 
                           o.Check_in_date, o.Check_out_date, c.Phone_int,
                           o.Order_price_int
                    FROM Orders o
                    JOIN Room r ON o.ID_Room_int = r.ID_Room_int
                    JOIN Client c ON o.ID_Client_int = c.ID_Client_int
                    WHERE o.Status = 'Активен'
                    ORDER BY o.Check_out_date
                    LIMIT 10";

                DataTable activeStays = DBConnection.ExecuteQuery(query);

                if (activeStays.Rows.Count > 0)
                {
                    foreach (DataRow row in activeStays.Rows)
                    {
                        Border card = CreateCheckInOutCard(row, false);
                        stack.Children.Add(card);
                    }
                }
                else
                {
                    stack.Children.Add(new TextBlock
                    {
                        Text = "Нет активных постояльцев",
                        FontStyle = FontStyles.Italic,
                        Foreground = Brushes.Gray,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        Margin = new Thickness(0, 20, 0, 20)
                    });
                }
            }
            catch (Exception ex)
            {
                stack.Children.Add(new TextBlock
                {
                    Text = $"Ошибка: {ex.Message}",
                    Foreground = Brushes.Red,
                    Margin = new Thickness(20)
                });
            }

            panel.Child = stack;
            return panel;
        }

        private Border CreateCheckInOutCard(DataRow row, bool isCheckIn)
        {
            Border card = new Border
            {
                Background = isCheckIn ?
                    new SolidColorBrush(Color.FromRgb(240, 249, 235)) :
                    new SolidColorBrush(Color.FromRgb(254, 243, 199)),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(15),
                Margin = new Thickness(20, 0, 20, 10)
            };

            Grid grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            // Информация
            StackPanel infoPanel = new StackPanel
            {
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(infoPanel, 0);

            TextBlock clientName = new TextBlock
            {
                Text = row["Client_name_str"].ToString(),
                FontWeight = FontWeights.Bold,
                FontSize = 14
            };
            infoPanel.Children.Add(clientName);

            StackPanel detailsPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(0, 5, 0, 0)
            };

            TextBlock roomInfo = new TextBlock
            {
                Text = $"Номер: {row["Room_number_str"]}",
                FontSize = 12,
                Foreground = Brushes.Gray,
                Margin = new Thickness(0, 0, 15, 0)
            };
            detailsPanel.Children.Add(roomInfo);

            if (isCheckIn)
            {
                TextBlock dates = new TextBlock
                {
                    Text = $"{Convert.ToDateTime(row["Check_in_date"]):dd.MM} - {Convert.ToDateTime(row["Check_out_date"]):dd.MM}",
                    FontSize = 12,
                    Foreground = Brushes.Gray
                };
                detailsPanel.Children.Add(dates);
            }
            else
            {
                DateTime checkOutDate = Convert.ToDateTime(row["Check_out_date"]);
                string checkOutText = checkOutDate == DateTime.Today ?
                    "Выезд сегодня" : $"Выезд: {checkOutDate:dd.MM}";

                TextBlock checkOutInfo = new TextBlock
                {
                    Text = checkOutText,
                    FontSize = 12,
                    Foreground = checkOutDate == DateTime.Today ? Brushes.Red : Brushes.Gray
                };
                detailsPanel.Children.Add(checkOutInfo);
            }

            infoPanel.Children.Add(detailsPanel);
            grid.Children.Add(infoPanel);

            // Кнопка действия
            Button actionButton = new Button
            {
                Content = isCheckIn ? "Заселить" : "Выезд",
                Style = (Style)FindResource("ActionButton"),
                Width = 80,
                Height = 30,
                Tag = row["ID_Order_int"],
                VerticalAlignment = VerticalAlignment.Center,
                Background = isCheckIn ?
                    new SolidColorBrush((Color)ColorConverter.ConvertFromString("#48bb78")) :
                    new SolidColorBrush((Color)ColorConverter.ConvertFromString("#e53e3e"))
            };

            if (isCheckIn)
            {
                actionButton.Click += (s, e) =>
                {
                    int orderId = Convert.ToInt32(((Button)s).Tag);
                    ProcessCheckIn(orderId);
                };
            }
            else
            {
                actionButton.Click += (s, e) =>
                {
                    int orderId = Convert.ToInt32(((Button)s).Tag);
                    ProcessCheckOut(orderId);
                };
            }

            Grid.SetColumn(actionButton, 1);
            grid.Children.Add(actionButton);

            card.Child = grid;
            return card;
        }

        private void ProcessCheckOut(int orderId)
        {
            var result = MessageBox.Show("Подтвердить выезд гостя?", "Подтверждение выезда",
                MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    string query = "UPDATE Orders SET Status = 'Завершен' WHERE ID_Order_int = @orderId";
                    int rows = DBConnection.ExecuteNonQuery(query,
                        new NpgsqlParameter("@orderId", orderId));

                    if (rows > 0)
                    {
                        // Обновляем статус номера на "Свободен"
                        // Сначала получаем ID номера
                        string getRoomQuery = "SELECT ID_Room_int FROM Orders WHERE ID_Order_int = @orderId";
                        object roomIdObj = DBConnection.ExecuteScalar(getRoomQuery,
                            new NpgsqlParameter("@orderId", orderId));

                        if (roomIdObj != null)
                        {
                            int roomId = Convert.ToInt32(roomIdObj);
                            string updateRoomQuery = "UPDATE Room SET Status = 'Свободен' WHERE ID_Room_int = @roomId";
                            DBConnection.ExecuteNonQuery(updateRoomQuery,
                                new NpgsqlParameter("@roomId", roomId));
                        }

                        MessageBox.Show("Выезд успешно оформлен", "Успех",
                            MessageBoxButton.OK, MessageBoxImage.Information);
                        ShowCheckInOutManagement();
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка выезда: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void ManualCheckIn()
        {
            ManualCheckInWindow window = new ManualCheckInWindow();
            window.ShowDialog();
            ShowCheckInOutManagement();
        }

        private void QuickCheckOut()
        {
            QuickCheckOutWindow window = new QuickCheckOutWindow();
            window.ShowDialog();
            ShowCheckInOutManagement();
        }

        private void CheckInGuest()
        {
            ShowCheckInOutManagement();
        }

        #endregion

        #region Управление клиентами

        private void ShowClientsManagement()
        {
            currentSection = "clients";
            txtPageTitle.Text = "Управление клиентами";
            contentContainer.Children.Clear();

            Grid grid = new Grid();
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            // Панель управления
            Border controlPanel = new Border
            {
                Background = Brushes.White,
                Margin = new Thickness(25, 25, 25, 15),
                Padding = new Thickness(20),
                CornerRadius = new CornerRadius(12),
                Effect = new DropShadowEffect
                {
                    BlurRadius = 15,
                    ShadowDepth = 2,
                    Color = Colors.Black,
                    Opacity = 0.1
                }
            };

            StackPanel controlStack = new StackPanel
            {
                Orientation = Orientation.Horizontal
            };

            Button addClientButton = CreateActionButton("➕ Добавить клиента", "#48bb78", 150, AddNewClient);
            controlStack.Children.Add(addClientButton);

            Button editClientButton = CreateActionButton("✏️ Редактировать", "#ed8936", 120, EditSelectedClient);
            controlStack.Children.Add(editClientButton);

            Button viewHistoryButton = CreateActionButton("📋 История бронирований", "#667eea", 160, ViewClientHistory);
            controlStack.Children.Add(viewHistoryButton);

            controlPanel.Child = controlStack;
            Grid.SetRow(controlPanel, 0);
            grid.Children.Add(controlPanel);

            // Таблица клиентов
            Border tableBorder = new Border
            {
                Background = Brushes.White,
                Margin = new Thickness(25, 0, 25, 25),
                CornerRadius = new CornerRadius(12),
                Effect = new DropShadowEffect
                {
                    BlurRadius = 15,
                    ShadowDepth = 2,
                    Color = Colors.Black,
                    Opacity = 0.1
                }
            };

            DataGrid clientsGrid = new DataGrid
            {
                Style = (Style)FindResource("CustomDataGridStyle"),
                Margin = new Thickness(1),
                AutoGenerateColumns = false,
                SelectionMode = DataGridSelectionMode.Single,
                IsReadOnly = true
            };

            // Настраиваем колонки
            clientsGrid.Columns.Add(new DataGridTextColumn
            {
                Header = "ID",
                Binding = new System.Windows.Data.Binding("[ID_Client_int]"),
                Width = 60
            });

            clientsGrid.Columns.Add(new DataGridTextColumn
            {
                Header = "ФИО",
                Binding = new System.Windows.Data.Binding("[Client_name_str]"),
                Width = 200
            });

            clientsGrid.Columns.Add(new DataGridTextColumn
            {
                Header = "Телефон",
                Binding = new System.Windows.Data.Binding("[Phone_int]"),
                Width = 120
            });

            clientsGrid.Columns.Add(new DataGridTextColumn
            {
                Header = "Email",
                Binding = new System.Windows.Data.Binding("[Mail_str]"),
                Width = 200
            });

            clientsGrid.Columns.Add(new DataGridTextColumn
            {
                Header = "Дата регистрации",
                Binding = new System.Windows.Data.Binding("[Created_date]"),
                Width = 150
            });

            // Загрузка данных
            try
            {
                string query = "SELECT * FROM Client ORDER BY Created_date DESC";
                DataTable clients = DBConnection.ExecuteQuery(query);
                clientsGrid.ItemsSource = clients.DefaultView;
                currentDataGrid = clientsGrid;
            }
            catch (Exception ex)
            {
                clientsGrid.ItemsSource = null;
                clientsGrid.Visibility = Visibility.Collapsed;

                TextBlock errorText = new TextBlock
                {
                    Text = $"Ошибка загрузки клиентов: {ex.Message}",
                    Foreground = Brushes.Red,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(20)
                };
                tableBorder.Child = errorText;
            }

            tableBorder.Child = clientsGrid;
            Grid.SetRow(tableBorder, 1);
            grid.Children.Add(tableBorder);

            contentContainer.Children.Add(grid);
        }

        private void AddNewClient()
        {
            ClientManagementWindow clientWindow = new ClientManagementWindow();
            if (clientWindow.ShowDialog() == true)
            {
                ShowClientsManagement();
            }
        }

        private void EditSelectedClient()
        {
            if (currentDataGrid?.SelectedItem != null)
            {
                DataRowView row = (DataRowView)currentDataGrid.SelectedItem;
                int clientId = Convert.ToInt32(row["ID_Client_int"]);

                ClientManagementWindow clientWindow = new ClientManagementWindow(clientId);
                if (clientWindow.ShowDialog() == true)
                {
                    ShowClientsManagement();
                }
            }
            else
            {
                MessageBox.Show("Выберите клиента для редактирования", "Информация",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void ViewClientHistory()
        {
            if (currentDataGrid?.SelectedItem != null)
            {
                DataRowView row = (DataRowView)currentDataGrid.SelectedItem;
                int clientId = Convert.ToInt32(row["ID_Client_int"]);
                string clientName = row["Client_name_str"].ToString();

                ClientHistoryWindow historyWindow = new ClientHistoryWindow(clientId, clientName);
                historyWindow.ShowDialog();
            }
            else
            {
                MessageBox.Show("Выберите клиента для просмотра истории", "Информация",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        #endregion

        #region Управление услугами

        private void ShowServicesManagement()
        {
            currentSection = "services";
            txtPageTitle.Text = "Управление услугами";
            contentContainer.Children.Clear();

            Grid grid = new Grid();
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            // Панель управления
            Border controlPanel = new Border
            {
                Background = Brushes.White,
                Margin = new Thickness(25, 25, 25, 15),
                Padding = new Thickness(20),
                CornerRadius = new CornerRadius(12),
                Effect = new DropShadowEffect
                {
                    BlurRadius = 15,
                    ShadowDepth = 2,
                    Color = Colors.Black,
                    Opacity = 0.1
                }
            };

            StackPanel controlStack = new StackPanel
            {
                Orientation = Orientation.Horizontal
            };

            Button addServiceButton = CreateActionButton("➕ Добавить услугу", "#48bb78", 150, AddNewService);
            controlStack.Children.Add(addServiceButton);

            Button editServiceButton = CreateActionButton("✏️ Редактировать", "#ed8936", 120, EditSelectedService);
            controlStack.Children.Add(editServiceButton);

            Button deleteServiceButton = CreateActionButton("🗑️ Удалить", "#e53e3e", 100, DeleteSelectedService);
            controlStack.Children.Add(deleteServiceButton);

            controlPanel.Child = controlStack;
            Grid.SetRow(controlPanel, 0);
            grid.Children.Add(controlPanel);

            // Таблица услуг
            Border tableBorder = new Border
            {
                Background = Brushes.White,
                Margin = new Thickness(25, 0, 25, 25),
                CornerRadius = new CornerRadius(12),
                Effect = new DropShadowEffect
                {
                    BlurRadius = 15,
                    ShadowDepth = 2,
                    Color = Colors.Black,
                    Opacity = 0.1
                }
            };

            DataGrid servicesGrid = new DataGrid
            {
                Style = (Style)FindResource("CustomDataGridStyle"),
                Margin = new Thickness(1),
                AutoGenerateColumns = false,
                SelectionMode = DataGridSelectionMode.Single,
                IsReadOnly = true
            };

            // Настраиваем колонки
            servicesGrid.Columns.Add(new DataGridTextColumn
            {
                Header = "ID",
                Binding = new System.Windows.Data.Binding("[ID_Service_int]"),
                Width = 60
            });

            servicesGrid.Columns.Add(new DataGridTextColumn
            {
                Header = "Название услуги",
                Binding = new System.Windows.Data.Binding("[Service_name_str]"),
                Width = 200
            });

            servicesGrid.Columns.Add(new DataGridTextColumn
            {
                Header = "Цена",
                Binding = new System.Windows.Data.Binding("[Service_price_int]"),
                Width = 100
            });

            // Загрузка данных
            try
            {
                string query = "SELECT * FROM Service ORDER BY Service_name_str";
                DataTable services = DBConnection.ExecuteQuery(query);
                servicesGrid.ItemsSource = services.DefaultView;
                currentDataGrid = servicesGrid;
            }
            catch (Exception ex)
            {
                servicesGrid.ItemsSource = null;
                servicesGrid.Visibility = Visibility.Collapsed;

                TextBlock errorText = new TextBlock
                {
                    Text = $"Ошибка загрузки услуг: {ex.Message}",
                    Foreground = Brushes.Red,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(20)
                };
                tableBorder.Child = errorText;
            }

            tableBorder.Child = servicesGrid;
            Grid.SetRow(tableBorder, 1);
            grid.Children.Add(tableBorder);

            contentContainer.Children.Add(grid);
        }

        private void AddNewService()
        {
            ServiceManagementWindow serviceWindow = new ServiceManagementWindow();
            if (serviceWindow.ShowDialog() == true)
            {
                ShowServicesManagement();
            }
        }

        private void EditSelectedService()
        {
            if (currentDataGrid?.SelectedItem != null)
            {
                DataRowView row = (DataRowView)currentDataGrid.SelectedItem;
                int serviceId = Convert.ToInt32(row["ID_Service_int"]);

                ServiceManagementWindow serviceWindow = new ServiceManagementWindow(serviceId);
                if (serviceWindow.ShowDialog() == true)
                {
                    ShowServicesManagement();
                }
            }
            else
            {
                MessageBox.Show("Выберите услугу для редактирования", "Информация",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void DeleteSelectedService()
        {
            if (currentDataGrid?.SelectedItem != null)
            {
                DataRowView row = (DataRowView)currentDataGrid.SelectedItem;
                int serviceId = Convert.ToInt32(row["ID_Service_int"]);
                string serviceName = row["Service_name_str"].ToString();

                var result = MessageBox.Show($"Вы уверены, что хотите удалить услугу '{serviceName}'?",
                    "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Warning);

                if (result == MessageBoxResult.Yes)
                {
                    try
                    {
                        string deleteQuery = "DELETE FROM Service WHERE ID_Service_int = @serviceId";
                        int rows = DBConnection.ExecuteNonQuery(deleteQuery,
                            new NpgsqlParameter("@serviceId", serviceId));

                        if (rows > 0)
                        {
                            MessageBox.Show("Услуга успешно удалена", "Успех",
                                MessageBoxButton.OK, MessageBoxImage.Information);
                            ShowServicesManagement();
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Ошибка удаления: {ex.Message}", "Ошибка",
                            MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            else
            {
                MessageBox.Show("Выберите услугу для удаления", "Информация",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        #endregion

        #region Календарь занятости

        private TabControl roomTabs;
        private ScrollViewer calendarScrollViewer;
        private StackPanel calendarStack;
        private bool isCalendarInitialized = false;

        private void ShowCalendar()
        {
            currentCalendarMonth = DateTime.Now;
            currentSection = "calendar";
            txtPageTitle.Text = "Календарь занятости номеров";
            contentContainer.Children.Clear();

            // Главный контейнер с двумя строками: управление и календарь
            Grid mainGrid = new Grid();
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Панель управления и вкладки
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // Календарь

            // 1. Верхняя панель с управлением и вкладками
            Border topPanel = CreateCalendarTopPanel();
            Grid.SetRow(topPanel, 0);
            mainGrid.Children.Add(topPanel);

            // 2. Область календаря
            Border calendarPanel = new Border
            {
                Background = Brushes.White,
                Margin = new Thickness(25, 10, 25, 25),
                CornerRadius = new CornerRadius(12),
                Effect = new DropShadowEffect
                {
                    BlurRadius = 15,
                    ShadowDepth = 2,
                    Color = Colors.Black,
                    Opacity = 0.1
                }
            };

            // ScrollViewer для календаря
            calendarScrollViewer = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                VerticalContentAlignment = VerticalAlignment.Top
            };

            // StackPanel для календаря
            calendarStack = new StackPanel
            {
                Margin = new Thickness(20),
                MinWidth = 900
            };

            // Создаем начальный календарь
            UpdateCalendarContent(0, "Все номера");

            calendarScrollViewer.Content = calendarStack;
            calendarPanel.Child = calendarScrollViewer;
            Grid.SetRow(calendarPanel, 1);
            mainGrid.Children.Add(calendarPanel);

            isCalendarInitialized = true;
            contentContainer.Children.Add(mainGrid);
        }

        private Border CreateCalendarTopPanel()
        {
            Border panel = new Border
            {
                Background = Brushes.White,
                Margin = new Thickness(25, 25, 25, 10),
                Padding = new Thickness(20),
                CornerRadius = new CornerRadius(12),
                Effect = new DropShadowEffect
                {
                    BlurRadius = 15,
                    ShadowDepth = 2,
                    Color = Colors.Black,
                    Opacity = 0.1
                }
            };

            Grid grid = new Grid();
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Навигация
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Вкладки

            // 1. Панель навигации по месяцам
            StackPanel navigationPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 15)
            };

            // Навигация по месяцам
            Button prevMonthButton = CreateActionButton("◀ Предыдущий месяц", "#667eea", 150, () =>
            {
                currentCalendarMonth = currentCalendarMonth.AddMonths(-1);
                UpdateCalendarDisplay();
            });
            navigationPanel.Children.Add(prevMonthButton);

            TextBlock currentMonthText = new TextBlock
            {
                Name = "currentMonthText",
                Text = currentCalendarMonth.ToString("MMMM yyyy"),
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(20, 0, 20, 0),
                Width = 150,
                TextAlignment = TextAlignment.Center
            };
            navigationPanel.Children.Add(currentMonthText);

            Button nextMonthButton = CreateActionButton("Следующий месяц ▶", "#667eea", 150, () =>
            {
                currentCalendarMonth = currentCalendarMonth.AddMonths(1);
                UpdateCalendarDisplay();
            });
            navigationPanel.Children.Add(nextMonthButton);

            Grid.SetRow(navigationPanel, 0);
            grid.Children.Add(navigationPanel);

            // 2. Панель с вкладками
            Border tabsPanel = CreateRoomTabsPanel();
            Grid.SetRow(tabsPanel, 1);
            grid.Children.Add(tabsPanel);

            panel.Child = grid;
            return panel;
        }

        private Border CreateRoomTabsPanel()
        {
            Border panel = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(248, 250, 252)),
                Margin = new Thickness(0, 5, 0, 0),
                Padding = new Thickness(10, 12, 10, 12),
                CornerRadius = new CornerRadius(8),
                Height = 95
            };

            StackPanel mainStack = new StackPanel();

            TextBlock tabsTitle = new TextBlock
            {
                Text = "Выберите номер:",
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 10)
            };
            mainStack.Children.Add(tabsTitle);

            // ScrollViewer для вкладок
            ScrollViewer tabsScrollViewer = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                Height = 55,
                VerticalAlignment = VerticalAlignment.Center
            };

            // Создаем TabControl для вкладок
            roomTabs = new TabControl
            {
                Height = 50,
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0)
            };

            // Стиль для вкладок с увеличенной высотой
            Style tabItemStyle = new Style(typeof(TabItem));
            tabItemStyle.Setters.Add(new Setter(TabItem.PaddingProperty, new Thickness(8, 6, 8, 6)));
            tabItemStyle.Setters.Add(new Setter(TabItem.MarginProperty, new Thickness(2, 1, 2, 1)));
            tabItemStyle.Setters.Add(new Setter(TabItem.BorderThicknessProperty, new Thickness(1)));
            tabItemStyle.Setters.Add(new Setter(TabItem.BorderBrushProperty, Brushes.LightGray));
            tabItemStyle.Setters.Add(new Setter(TabItem.BackgroundProperty, Brushes.White));
            tabItemStyle.Setters.Add(new Setter(TabItem.ForegroundProperty, Brushes.Black));
            tabItemStyle.Setters.Add(new Setter(TabItem.FontSizeProperty, 12.0));
            tabItemStyle.Setters.Add(new Setter(TabItem.MinHeightProperty, 45.0));

            // Стиль для выбранной вкладки
            Trigger selectedTrigger = new Trigger
            {
                Property = TabItem.IsSelectedProperty,
                Value = true
            };
            selectedTrigger.Setters.Add(new Setter(TabItem.BackgroundProperty, new SolidColorBrush(Color.FromRgb(66, 153, 225))));
            selectedTrigger.Setters.Add(new Setter(TabItem.ForegroundProperty, Brushes.White));
            selectedTrigger.Setters.Add(new Setter(TabItem.FontWeightProperty, FontWeights.Bold));
            selectedTrigger.Setters.Add(new Setter(TabItem.BorderBrushProperty, new SolidColorBrush(Color.FromRgb(30, 136, 229))));

            tabItemStyle.Triggers.Add(selectedTrigger);

            roomTabs.ItemContainerStyle = tabItemStyle;

            // Загружаем номера во вкладки
            LoadRoomsIntoTabs();

            tabsScrollViewer.Content = roomTabs;
            mainStack.Children.Add(tabsScrollViewer);
            panel.Child = mainStack;

            return panel;
        }

        private void LoadRoomsIntoTabs()
        {
            try
            {
                string query = @"
            SELECT r.ID_Room_int, r.Room_number_str, r.Room_type,
                   CASE 
                       WHEN EXISTS (
                           SELECT 1 FROM Orders o 
                           WHERE o.ID_Room_int = r.ID_Room_int 
                           AND o.Status IN ('Забронирован', 'Активен')
                           AND CURRENT_DATE BETWEEN o.Check_in_date AND o.Check_out_date
                       ) THEN 'Занят'
                       ELSE 'Свободен'
                   END as Status
            FROM Room r
            ORDER BY r.Room_number_str";

                DataTable roomsData = DBConnection.ExecuteQuery(query);
                allRooms.Clear();

                roomTabs.Items.Clear();

                // Вкладка "Все номера"
                TabItem allRoomsTab = new TabItem
                {
                    Header = CreateRoomTabHeader("Все номера", "", "all", true),
                    Tag = 0,
                    Width = 125,
                    Height = 45
                };
                roomTabs.Items.Add(allRoomsTab);

                foreach (DataRow row in roomsData.Rows)
                {
                    int roomId = Convert.ToInt32(row["ID_Room_int"]);
                    string roomNumber = row["Room_number_str"].ToString();
                    string roomType = row["Room_type"].ToString();
                    string status = row["Status"].ToString();

                    RoomData room = new RoomData
                    {
                        RoomId = roomId,
                        RoomNumber = roomNumber,
                        RoomType = roomType,
                        Status = status,
                        Bookings = new List<BookingData>()
                    };

                    allRooms.Add(room);

                    // Создаем вкладку для номера
                    TabItem roomTab = new TabItem
                    {
                        Header = CreateRoomTabHeader(roomNumber, roomType, status, false),
                        Tag = roomId,
                        Width = 125,
                        Height = 45
                    };
                    roomTabs.Items.Add(roomTab);
                }

                // Устанавливаем обработчик изменения вкладки
                roomTabs.SelectionChanged += (s, e) =>
                {
                    if (roomTabs.SelectedItem is TabItem selectedTab)
                    {
                        UpdateCalendarDisplay();
                    }
                };

                // Выбираем первую вкладку ("Все номера")
                roomTabs.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки номеров: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private StackPanel CreateRoomTabHeader(string roomNumber, string roomType, string status, bool isAllRooms)
        {
            StackPanel headerPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(3, 0, 3, 0),
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
                Height = 35
            };

            // Иконка номера
            TextBlock roomIcon = new TextBlock
            {
                Text = isAllRooms ? "📊" : "🏨",
                FontSize = 14,
                Margin = new Thickness(0, 0, 6, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            headerPanel.Children.Add(roomIcon);

            // Основной текст
            StackPanel textPanel = new StackPanel
            {
                VerticalAlignment = VerticalAlignment.Center
            };

            // Номер комнаты или "Все номера"
            TextBlock numberText = new TextBlock
            {
                Text = isAllRooms ? "Все" : $"№{roomNumber}",
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                TextWrapping = TextWrapping.NoWrap
            };
            textPanel.Children.Add(numberText);

            // Тип номера в скобках (если не "Все номера")
            if (!string.IsNullOrEmpty(roomType) && !isAllRooms)
            {
                TextBlock typeText = new TextBlock
                {
                    Text = roomType.Length > 10 ? roomType.Substring(0, 8) + ".." : roomType,
                    FontSize = 10,
                    Foreground = Brushes.Gray,
                    TextWrapping = TextWrapping.NoWrap,
                    Margin = new Thickness(0, 1, 0, 0)
                };
                textPanel.Children.Add(typeText);
            }

            headerPanel.Children.Add(textPanel);

            // Индикатор статуса (если не "Все номера")
            if (!isAllRooms)
            {
                Border statusIndicator = new Border
                {
                    Width = 8,
                    Height = 8,
                    CornerRadius = new CornerRadius(4),
                    Margin = new Thickness(6, 0, 0, 0),
                    VerticalAlignment = VerticalAlignment.Center,
                    Background = status == "Занят" ?
                        new SolidColorBrush(Color.FromRgb(220, 38, 38)) : // Красный
                        new SolidColorBrush(Color.FromRgb(34, 197, 94)),  // Зеленый
                    ToolTip = status == "Занят" ? "Занят" : "Свободен"
                };
                headerPanel.Children.Add(statusIndicator);
            }

            return headerPanel;
        }

        private void UpdateCalendarDisplay()
        {
            // Проверяем, инициализирован ли календарь
            if (!isCalendarInitialized || calendarStack == null)
            {
                return;
            }

            // Получаем выбранный номер из вкладки
            int selectedRoomId = 0;
            string selectedRoomInfo = "Все номера";

            if (roomTabs.SelectedItem is TabItem selectedTab)
            {
                selectedRoomId = (int)selectedTab.Tag;
                if (selectedTab.Header is StackPanel headerPanel)
                {
                    // Извлекаем информацию из заголовка
                    var textPanel = headerPanel.Children[1] as StackPanel;
                    if (textPanel?.Children[0] is TextBlock numberText)
                    {
                        selectedRoomInfo = numberText.Text == "Все" ? "Все номера" : $"№{numberText.Text.Replace("№", "")}";
                    }
                }
            }

            // Обновляем заголовок страницы
            txtPageTitle.Text = $"Календарь занятости - {selectedRoomInfo} ({currentCalendarMonth:MMMM yyyy})";

            // Обновляем содержимое календаря
            UpdateCalendarContent(selectedRoomId, selectedRoomInfo);
        }

        private void UpdateCalendarContent(int selectedRoomId, string selectedRoomInfo)
        {
            // Проверяем, что calendarStack существует
            if (calendarStack == null)
                return;

            // Сохраняем текущий скролл позицию
            double verticalOffset = calendarScrollViewer?.VerticalOffset ?? 0;
            double horizontalOffset = calendarScrollViewer?.HorizontalOffset ?? 0;

            calendarStack.Children.Clear();

            // Заголовок
            StackPanel headerPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 20)
            };

            TextBlock monthTitle = new TextBlock
            {
                Text = currentCalendarMonth.ToString("MMMM yyyy"),
                FontSize = 18,
                FontWeight = FontWeights.Bold
            };
            headerPanel.Children.Add(monthTitle);

            TextBlock roomInfoText = new TextBlock
            {
                Text = $" - {selectedRoomInfo}",
                FontSize = 18,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(10, 0, 0, 0),
                Foreground = Brushes.DarkBlue
            };
            headerPanel.Children.Add(roomInfoText);

            calendarStack.Children.Add(headerPanel);

            // Создаем календарную сетку
            Grid calendarGrid = CreateCalendarGrid(selectedRoomId);
            calendarStack.Children.Add(calendarGrid);

            // Восстанавливаем позицию скролла
            if (calendarScrollViewer != null)
            {
                // Используем Dispatcher для восстановления позиции после рендеринга
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    calendarScrollViewer.ScrollToVerticalOffset(verticalOffset);
                    calendarScrollViewer.ScrollToHorizontalOffset(horizontalOffset);
                }), DispatcherPriority.Render);
            }
        }

        private Grid CreateCalendarGrid(int selectedRoomId)
        {
            Grid calendarGrid = new Grid();
            calendarGrid.Margin = new Thickness(0, 10, 0, 0);
            calendarGrid.MinWidth = 900;

            // Создаем 7 колонок для дней недели
            for (int i = 0; i < 7; i++)
            {
                calendarGrid.ColumnDefinitions.Add(new ColumnDefinition
                {
                    Width = new GridLength(1, GridUnitType.Star),
                    MinWidth = 135
                });
            }

            // Заголовки дней недели
            string[] daysOfWeek = { "Пн", "Вт", "Ср", "Чт", "Пт", "Сб", "Вс" };
            calendarGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            for (int i = 0; i < 7; i++)
            {
                Border dayHeader = new Border
                {
                    Background = new SolidColorBrush(Color.FromRgb(226, 232, 240)),
                    BorderBrush = Brushes.LightGray,
                    BorderThickness = new Thickness(0, 0, 1, 1),
                    Padding = new Thickness(10),
                    Height = 40,
                    MinWidth = 135
                };

                TextBlock dayText = new TextBlock
                {
                    Text = daysOfWeek[i],
                    FontWeight = FontWeights.Bold,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    FontSize = 14
                };
                dayHeader.Child = dayText;

                Grid.SetColumn(dayHeader, i);
                Grid.SetRow(dayHeader, 0);
                calendarGrid.Children.Add(dayHeader);
            }

            // Загружаем данные о бронированиях
            DateTime firstDayOfMonth = new DateTime(currentCalendarMonth.Year, currentCalendarMonth.Month, 1);
            DateTime lastDayOfMonth = firstDayOfMonth.AddMonths(1).AddDays(-1);
            List<BookingData> bookings = LoadBookingsForCalendar(selectedRoomId, firstDayOfMonth, lastDayOfMonth);

            // Получаем дни месяца
            int daysInMonth = DateTime.DaysInMonth(currentCalendarMonth.Year, currentCalendarMonth.Month);

            // Получаем день недели первого дня месяца (1 = Monday, 7 = Sunday)
            int firstDayOfWeek = ((int)firstDayOfMonth.DayOfWeek == 0) ? 7 : (int)firstDayOfMonth.DayOfWeek;

            // Вычисляем количество строк в календаре
            int totalCells = daysInMonth + (firstDayOfWeek - 1);
            int weeks = (int)Math.Ceiling(totalCells / 7.0);

            // Создаем строки - уменьшаем высоту ячеек
            for (int i = 0; i < weeks; i++)
            {
                calendarGrid.RowDefinitions.Add(new RowDefinition
                {
                    Height = new GridLength(1, GridUnitType.Star),
                    MinHeight = 115
                });
            }

            // Заполняем календарь днями
            int dayCounter = 1;
            for (int row = 1; row <= weeks; row++)
            {
                for (int col = 0; col < 7; col++)
                {
                    Border dayCell = new Border
                    {
                        BorderBrush = Brushes.LightGray,
                        BorderThickness = new Thickness(0, 0, 1, 1),
                        Padding = new Thickness(6),
                        MinHeight = 115,
                        MinWidth = 135
                    };

                    // Определяем, нужно ли показывать день этого месяца
                    if ((row == 1 && col < (firstDayOfWeek - 1)) || dayCounter > daysInMonth)
                    {
                        // Пустая ячейка
                        dayCell.Background = Brushes.WhiteSmoke;
                        dayCell.ToolTip = "Не входит в текущий месяц";
                    }
                    else
                    {
                        DateTime currentDate = new DateTime(currentCalendarMonth.Year, currentCalendarMonth.Month, dayCounter);

                        // Получаем бронирования на этот день
                        var dayBookings = bookings
                            .Where(b => currentDate >= b.CheckIn && currentDate <= b.CheckOut)
                            .ToList();

                        bool isOccupied = dayBookings.Count > 0;

                        // Определяем цвет ячейки
                        if (currentDate == DateTime.Today)
                        {
                            dayCell.Background = new SolidColorBrush(Color.FromRgb(219, 234, 254)); // Сегодня
                        }
                        else if (isOccupied)
                        {
                            dayCell.Background = new SolidColorBrush(Color.FromRgb(254, 226, 226)); // Занят
                        }
                        else
                        {
                            dayCell.Background = new SolidColorBrush(Color.FromRgb(220, 252, 231)); // Свободен
                        }

                        StackPanel cellContent = new StackPanel
                        {
                            VerticalAlignment = VerticalAlignment.Top
                        };

                        // Дата
                        TextBlock dateText = new TextBlock
                        {
                            Text = dayCounter.ToString(),
                            FontWeight = FontWeights.Bold,
                            HorizontalAlignment = HorizontalAlignment.Left,
                            FontSize = 13,
                            Margin = new Thickness(0, 0, 0, 3)
                        };
                        cellContent.Children.Add(dateText);

                        if (isOccupied)
                        {
                            // Счетчик гостей
                            TextBlock guestCountText = new TextBlock
                            {
                                Text = $"👥 {dayBookings.Count} гост.",
                                FontSize = 10,
                                FontWeight = FontWeights.SemiBold,
                                Margin = new Thickness(0, 0, 0, 2),
                                Foreground = Brushes.DarkRed
                            };
                            cellContent.Children.Add(guestCountText);

                            // Отображаем первых 2-3 гостей
                            StackPanel guestsPanel = new StackPanel
                            {
                                Margin = new Thickness(0, 1, 0, 0)
                            };

                            int displayCount = Math.Min(dayBookings.Count, 3);
                            for (int i = 0; i < displayCount; i++)
                            {
                                var booking = dayBookings[i];
                                string guestName = booking.GuestName.Length > 12 ?
                                    booking.GuestName.Substring(0, 10) + ".." : booking.GuestName;

                                TextBlock guestText = new TextBlock
                                {
                                    Text = $"• {guestName}",
                                    FontSize = 9,
                                    FontStyle = FontStyles.Italic,
                                    TextWrapping = TextWrapping.Wrap,
                                    Foreground = Brushes.DarkRed,
                                    Margin = new Thickness(0, 0, 0, 0.5),
                                    MaxWidth = 120
                                };
                                guestsPanel.Children.Add(guestText);
                            }

                            if (dayBookings.Count > 3)
                            {
                                TextBlock moreText = new TextBlock
                                {
                                    Text = $"... и ещё {dayBookings.Count - 3}",
                                    FontSize = 8,
                                    FontStyle = FontStyles.Italic,
                                    Foreground = Brushes.Gray
                                };
                                guestsPanel.Children.Add(moreText);
                            }

                            cellContent.Children.Add(guestsPanel);

                            // Собираем информацию для ToolTip
                            List<string> tooltipInfo = new List<string>
                    {
                        $"📅 Дата: {currentDate:dd.MM.yyyy}",
                        $"📊 Статус: Занят",
                        $"👥 Всего гостей: {dayBookings.Count}"
                    };

                            // Добавляем информацию о номерах
                            if (selectedRoomId == 0)
                            {
                                var roomGroups = dayBookings
                                    .GroupBy(b => $"№{b.RoomNumber} ({b.RoomType})")
                                    .Select(g => $"{g.Key}: {g.Count()} гост.");

                                tooltipInfo.Add("");
                                tooltipInfo.Add("🏨 Номера:");
                                tooltipInfo.AddRange(roomGroups.Take(4));

                                if (roomGroups.Count() > 4)
                                {
                                    tooltipInfo.Add($"... и ещё {roomGroups.Count() - 4} номеров");
                                }
                            }
                            else
                            {
                                tooltipInfo.Add("");
                                tooltipInfo.Add("👤 Гости:");
                                tooltipInfo.AddRange(dayBookings.Select(b => $"• {b.GuestName}"));
                            }

                            dayCell.ToolTip = string.Join("\n", tooltipInfo);
                        }
                        else
                        {
                            dayCell.ToolTip = $"📅 Дата: {currentDate:dd.MM.yyyy}\n📊 Статус: Свободен";
                        }

                        dayCell.Child = cellContent;
                        dayCounter++;
                    }

                    Grid.SetColumn(dayCell, col);
                    Grid.SetRow(dayCell, row);
                    calendarGrid.Children.Add(dayCell);
                }
            }

            // Добавляем легенду
            calendarGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            Border legendBorder = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(248, 250, 252)),
                Padding = new Thickness(10),
                Margin = new Thickness(0, 15, 0, 0),
                CornerRadius = new CornerRadius(6),
                Height = 40
            };

            StackPanel legendPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center
            };

            AddLegendItem(legendPanel, "Сегодня", Color.FromRgb(219, 234, 254));
            AddLegendItem(legendPanel, "Свободен", Color.FromRgb(220, 252, 231));
            AddLegendItem(legendPanel, "Занят", Color.FromRgb(254, 226, 226));

            legendBorder.Child = legendPanel;
            Grid.SetColumnSpan(legendBorder, 7);
            Grid.SetRow(legendBorder, weeks + 1);
            calendarGrid.Children.Add(legendBorder);

            return calendarGrid;
        }

        private List<BookingData> LoadBookingsForCalendar(int roomId, DateTime startDate, DateTime endDate)
        {
            List<BookingData> bookings = new List<BookingData>();

            try
            {
                string query = @"
            SELECT 
                o.Client_name_str, 
                o.Check_in_date, 
                o.Check_out_date, 
                r.Room_number_str,
                r.Room_type,
                o.Status
            FROM Orders o
            JOIN Room r ON o.ID_Room_int = r.ID_Room_int
            WHERE o.Status IN ('Забронирован', 'Активен')
            AND (
                (o.Check_in_date <= @endDate AND o.Check_out_date >= @startDate)
            )";

                NpgsqlParameter[] parameters;

                if (roomId > 0)
                {
                    query += " AND o.ID_Room_int = @roomId";
                    parameters = new NpgsqlParameter[]
                    {
                new NpgsqlParameter("@startDate", startDate),
                new NpgsqlParameter("@endDate", endDate),
                new NpgsqlParameter("@roomId", roomId)
                    };
                }
                else
                {
                    parameters = new NpgsqlParameter[]
                    {
                new NpgsqlParameter("@startDate", startDate),
                new NpgsqlParameter("@endDate", endDate)
                    };
                }

                query += " ORDER BY o.Check_in_date, r.Room_number_str, o.Client_name_str";

                DataTable bookingsData = DBConnection.ExecuteQuery(query, parameters);

                foreach (DataRow row in bookingsData.Rows)
                {
                    bookings.Add(new BookingData
                    {
                        GuestName = row["Client_name_str"].ToString(),
                        CheckIn = Convert.ToDateTime(row["Check_in_date"]),
                        CheckOut = Convert.ToDateTime(row["Check_out_date"]),
                        RoomNumber = row["Room_number_str"].ToString(),
                        RoomType = row["Room_type"].ToString(),
                        Status = row["Status"].ToString()
                    });
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка загрузки бронирований: {ex.Message}");
            }

            return bookings;
        }

        private void AddLegendItem(StackPanel panel, string text, Color color)
        {
            StackPanel itemPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(10, 0, 10, 0),
                VerticalAlignment = VerticalAlignment.Center
            };

            Border colorBox = new Border
            {
                Width = 18,
                Height = 18,
                Background = new SolidColorBrush(color),
                BorderBrush = Brushes.Gray,
                BorderThickness = new Thickness(1),
                Margin = new Thickness(0, 0, 5, 0)
            };

            TextBlock legendText = new TextBlock
            {
                Text = text,
                VerticalAlignment = VerticalAlignment.Center,
                FontSize = 11
            };

            itemPanel.Children.Add(colorBox);
            itemPanel.Children.Add(legendText);
            panel.Children.Add(itemPanel);
        }

        private class RoomData
        {
            public int RoomId { get; set; }
            public string RoomNumber { get; set; }
            public string RoomType { get; set; }
            public string Status { get; set; }
            public List<BookingData> Bookings { get; set; }
        }

        private class BookingData
        {
            public string GuestName { get; set; }
            public DateTime CheckIn { get; set; }
            public DateTime CheckOut { get; set; }
            public string RoomNumber { get; set; }
            public string RoomType { get; set; }
            public string Status { get; set; }
        }
        #endregion

        #region Управление сотрудниками

        private void ShowEmployeesManagement()
        {
            currentSection = "employees";
            txtPageTitle.Text = "Управление сотрудниками";
            contentContainer.Children.Clear();

            Grid grid = new Grid();
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            // Панель управления
            Border controlPanel = new Border
            {
                Background = Brushes.White,
                Margin = new Thickness(25, 25, 25, 15),
                Padding = new Thickness(20),
                CornerRadius = new CornerRadius(12),
                Effect = new DropShadowEffect
                {
                    BlurRadius = 15,
                    ShadowDepth = 2,
                    Color = Colors.Black,
                    Opacity = 0.1
                }
            };

            StackPanel controlStack = new StackPanel
            {
                Orientation = Orientation.Horizontal
            };

            Button addEmployeeButton = CreateActionButton("➕ Добавить сотрудника", "#48bb78", 160, AddNewEmployee);
            controlStack.Children.Add(addEmployeeButton);

            Button editEmployeeButton = CreateActionButton("✏️ Редактировать", "#ed8936", 120, EditSelectedEmployee);
            controlStack.Children.Add(editEmployeeButton);

            controlPanel.Child = controlStack;
            Grid.SetRow(controlPanel, 0);
            grid.Children.Add(controlPanel);

            // Таблица сотрудников
            Border tableBorder = new Border
            {
                Background = Brushes.White,
                Margin = new Thickness(25, 0, 25, 25),
                CornerRadius = new CornerRadius(12),
                Effect = new DropShadowEffect
                {
                    BlurRadius = 15,
                    ShadowDepth = 2,
                    Color = Colors.Black,
                    Opacity = 0.1
                }
            };

            DataGrid employeesGrid = new DataGrid
            {
                Style = (Style)FindResource("CustomDataGridStyle"),
                Margin = new Thickness(1),
                AutoGenerateColumns = false,
                SelectionMode = DataGridSelectionMode.Single,
                IsReadOnly = true
            };

            // Настраиваем колонки
            employeesGrid.Columns.Add(new DataGridTextColumn
            {
                Header = "ID",
                Binding = new System.Windows.Data.Binding("[ID_Employee_int]"),
                Width = 60
            });

            employeesGrid.Columns.Add(new DataGridTextColumn
            {
                Header = "ФИО",
                Binding = new System.Windows.Data.Binding("[Employee_name_str]"),
                Width = 200
            });

            employeesGrid.Columns.Add(new DataGridTextColumn
            {
                Header = "Должность",
                Binding = new System.Windows.Data.Binding("[Post_str]"),
                Width = 150
            });

            employeesGrid.Columns.Add(new DataGridTextColumn
            {
                Header = "Телефон",
                Binding = new System.Windows.Data.Binding("[Phone_int]"),
                Width = 120
            });

            employeesGrid.Columns.Add(new DataGridTextColumn
            {
                Header = "Email",
                Binding = new System.Windows.Data.Binding("[Mail_str]"),
                Width = 200
            });

            employeesGrid.Columns.Add(new DataGridTextColumn
            {
                Header = "Дата приема",
                Binding = new System.Windows.Data.Binding("[Created_date]"),
                Width = 150
            });

            // Загрузка данных
            try
            {
                string query = @"
                    SELECT e.*, p.Post_name_str as Post_str
                    FROM Employee e
                    LEFT JOIN Post p ON e.ID_Post_int = p.ID_Post_int
                    ORDER BY e.Created_date DESC";

                DataTable employees = DBConnection.ExecuteQuery(query);
                employeesGrid.ItemsSource = employees.DefaultView;
                currentDataGrid = employeesGrid;
            }
            catch (Exception ex)
            {
                employeesGrid.ItemsSource = null;
                employeesGrid.Visibility = Visibility.Collapsed;

                TextBlock errorText = new TextBlock
                {
                    Text = $"Ошибка загрузки сотрудников: {ex.Message}",
                    Foreground = Brushes.Red,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(20)
                };
                tableBorder.Child = errorText;
            }

            tableBorder.Child = employeesGrid;
            Grid.SetRow(tableBorder, 1);
            grid.Children.Add(tableBorder);

            contentContainer.Children.Add(grid);
        }

        private void AddNewEmployee()
        {
            EmployeeManagementWindow employeeWindow = new EmployeeManagementWindow();
            if (employeeWindow.ShowDialog() == true)
            {
                ShowEmployeesManagement();
            }
        }

        private void EditSelectedEmployee()
        {
            if (currentDataGrid?.SelectedItem != null)
            {
                DataRowView row = (DataRowView)currentDataGrid.SelectedItem;
                int employeeId = Convert.ToInt32(row["ID_Employee_int"]);

                EmployeeManagementWindow employeeWindow = new EmployeeManagementWindow(employeeId);
                if (employeeWindow.ShowDialog() == true)
                {
                    ShowEmployeesManagement();
                }
            }
            else
            {
                MessageBox.Show("Выберите сотрудника для редактирования", "Информация",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }


        #endregion

        #region Настройки системы

        private void ShowSettings()
        {
            currentSection = "settings";
            txtPageTitle.Text = "Настройки системы";
            contentContainer.Children.Clear();

            TabControl settingsTabs = new TabControl
            {
                Margin = new Thickness(25)
            };

            // Основные настройки
            TabItem generalTab = new TabItem
            {
                Header = "Основные"
            };
            generalTab.Content = CreateGeneralSettingsPanel();
            settingsTabs.Items.Add(generalTab);

            // Настройки бронирования
            TabItem bookingTab = new TabItem
            {
                Header = "Бронирование"
            };
            bookingTab.Content = new TextBlock
            {
                Text = "Настройки бронирования",
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                FontSize = 16
            };
            settingsTabs.Items.Add(bookingTab);

            // Настройки уведомлений
            TabItem notificationsTab = new TabItem
            {
                Header = "Уведомления"
            };
            notificationsTab.Content = new TextBlock
            {
                Text = "Настройки уведомлений",
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                FontSize = 16
            };
            settingsTabs.Items.Add(notificationsTab);

            contentContainer.Children.Add(settingsTabs);
        }

        private UIElement CreateGeneralSettingsPanel()
        {
            ScrollViewer scroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto
            };

            StackPanel panel = new StackPanel
            {
                Margin = new Thickness(20)
            };

            TextBlock title = new TextBlock
            {
                Text = "Основные настройки системы",
                FontSize = 18,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 20)
            };
            panel.Children.Add(title);

            // Настройки отеля
            Border hotelSettings = CreateSettingsSection("Настройки отеля", new[]
            {
                new SettingItem { Label = "Название отеля", Value = "Отель Престиж", Type = SettingType.Text },
                new SettingItem { Label = "Адрес", Value = "ул. Примерная, 123", Type = SettingType.Text },
                new SettingItem { Label = "Контактный телефон", Value = "+7 (999) 123-45-67", Type = SettingType.Text },
                new SettingItem { Label = "Email отеля", Value = "info@hotel-prestige.ru", Type = SettingType.Text }
            });
            panel.Children.Add(hotelSettings);

            // Настройки системы
            Border systemSettings = CreateSettingsSection("Настройки системы", new[]
            {
                new SettingItem { Label = "Время заселения", Value = "14:00", Type = SettingType.Text },
                new SettingItem { Label = "Время выезда", Value = "12:00", Type = SettingType.Text },
                new SettingItem { Label = "Максимальный срок бронирования (дней)", Value = "30", Type = SettingType.Number },
                new SettingItem { Label = "Предоплата (%)", Value = "30", Type = SettingType.Number }
            });
            panel.Children.Add(systemSettings);

            // Кнопка сохранения
            Button saveButton = CreateActionButton("💾 Сохранить настройки", "#48bb78", 160, SaveSettings);
            saveButton.HorizontalAlignment = HorizontalAlignment.Right;
            saveButton.Margin = new Thickness(0, 20, 0, 0);
            panel.Children.Add(saveButton);

            scroll.Content = panel;
            return scroll;
        }

        private Border CreateSettingsSection(string title, SettingItem[] settings)
        {
            Border section = new Border
            {
                Background = Brushes.White,
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(20),
                Margin = new Thickness(0, 0, 0, 20),
                Effect = new DropShadowEffect
                {
                    BlurRadius = 10,
                    ShadowDepth = 1,
                    Color = Colors.Black,
                    Opacity = 0.1
                }
            };

            StackPanel panel = new StackPanel();

            TextBlock sectionTitle = new TextBlock
            {
                Text = title,
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 15)
            };
            panel.Children.Add(sectionTitle);

            foreach (var setting in settings)
            {
                StackPanel settingPanel = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Margin = new Thickness(0, 0, 0, 10)
                };

                TextBlock label = new TextBlock
                {
                    Text = setting.Label,
                    Width = 250,
                    VerticalAlignment = VerticalAlignment.Center
                };
                settingPanel.Children.Add(label);

                if (setting.Type == SettingType.Text)
                {
                    TextBox textBox = new TextBox
                    {
                        Text = setting.Value,
                        Width = 300,
                        VerticalAlignment = VerticalAlignment.Center,
                        Padding = new Thickness(5)
                    };
                    settingPanel.Children.Add(textBox);
                }
                else if (setting.Type == SettingType.Number)
                {
                    TextBox numberBox = new TextBox
                    {
                        Text = setting.Value,
                        Width = 100,
                        VerticalAlignment = VerticalAlignment.Center,
                        Padding = new Thickness(5)
                    };
                    settingPanel.Children.Add(numberBox);
                }

                panel.Children.Add(settingPanel);
            }

            section.Child = panel;
            return section;
        }

        private void SaveSettings()
        {
            MessageBox.Show("Настройки сохранены", "Успех",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private enum SettingType { Text, Number, Boolean }

        private class SettingItem
        {
            public string Label { get; set; }
            public string Value { get; set; }
            public SettingType Type { get; set; }
        }

        #endregion

        #region Управление отчётами

        private void ShowReports()
        {
            currentSection = "reports";
            txtPageTitle.Text = "Формирование отчётов";
            contentContainer.Children.Clear();

            Grid grid = new Grid();
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            // Панель управления отчётами
            Border controlPanel = CreateReportsControlPanel();
            Grid.SetRow(controlPanel, 0);
            grid.Children.Add(controlPanel);

            // Область предпросмотра отчёта
            Border previewPanel = new Border
            {
                Background = Brushes.White,
                Margin = new Thickness(25, 15, 25, 25),
                CornerRadius = new CornerRadius(12),
                Effect = new DropShadowEffect
                {
                    BlurRadius = 15,
                    ShadowDepth = 2,
                    Color = Colors.Black,
                    Opacity = 0.1
                }
            };

            ScrollViewer previewScroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Auto
            };

            StackPanel previewStack = new StackPanel
            {
                Margin = new Thickness(20)
            };

            TextBlock previewTitle = new TextBlock
            {
                Text = "Предпросмотр отчёта",
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 15)
            };
            previewStack.Children.Add(previewTitle);

            // DataGrid для отображения отчёта
            DataGrid reportDataGrid = new DataGrid
            {
                Name = "reportDataGrid",
                AutoGenerateColumns = true,
                CanUserAddRows = false,
                CanUserDeleteRows = false,
                IsReadOnly = true,
                MaxHeight = 400,
                Margin = new Thickness(0, 0, 0, 15),
                FontSize = 12,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Auto
            };

            // Стилизация DataGrid для лучшего отображения
            Style cellStyle = new Style(typeof(DataGridCell));
            cellStyle.Setters.Add(new Setter(TextBlock.TextAlignmentProperty, TextAlignment.Center));
            cellStyle.Setters.Add(new Setter(TextBlock.VerticalAlignmentProperty, VerticalAlignment.Center));
            cellStyle.Setters.Add(new Setter(DataGridCell.PaddingProperty, new Thickness(8, 6, 8, 6)));
            reportDataGrid.CellStyle = cellStyle;

            // Стиль для заголовков
            Style headerStyle = new Style(typeof(DataGridColumnHeader));
            headerStyle.Setters.Add(new Setter(BackgroundProperty, new SolidColorBrush(Color.FromRgb(66, 153, 225))));
            headerStyle.Setters.Add(new Setter(ForegroundProperty, Brushes.White));
            headerStyle.Setters.Add(new Setter(FontWeightProperty, FontWeights.Bold));
            headerStyle.Setters.Add(new Setter(PaddingProperty, new Thickness(10, 8, 10, 8)));
            headerStyle.Setters.Add(new Setter(HorizontalContentAlignmentProperty, HorizontalAlignment.Center));
            headerStyle.Setters.Add(new Setter(MinHeightProperty, 35.0));
            headerStyle.Setters.Add(new Setter(FontSizeProperty, 12.0));
            reportDataGrid.ColumnHeaderStyle = headerStyle;

            // Стиль для строк
            Style rowStyle = new Style(typeof(DataGridRow));
            Trigger alternatingTrigger = new Trigger
            {
                Property = ItemsControl.AlternationIndexProperty,
                Value = 1
            };
            alternatingTrigger.Setters.Add(new Setter(BackgroundProperty, new SolidColorBrush(Color.FromRgb(248, 250, 252))));
            rowStyle.Triggers.Add(alternatingTrigger);
            reportDataGrid.RowStyle = rowStyle;
            reportDataGrid.AlternationCount = 2;

            previewStack.Children.Add(reportDataGrid);

            // Панель кнопок экспорта
            StackPanel exportPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right
            };

            Button exportPdfButton = CreateActionButton("📊 Экспорт в PDF", "#667eea", 140, ExportReportToPDFFromDataGrid);
            exportPanel.Children.Add(exportPdfButton);

            Button exportExcelButton = CreateActionButton("📈 Экспорт в CSV", "#48bb78", 140, ExportToCSVFromDataGrid);
            exportPanel.Children.Add(exportExcelButton);

            previewStack.Children.Add(exportPanel);
            previewScroll.Content = previewStack;
            previewPanel.Child = previewScroll;

            Grid.SetRow(previewPanel, 1);
            grid.Children.Add(previewPanel);

            contentContainer.Children.Add(grid);
        }

        private Border CreateReportsControlPanel()
        {
            Border panel = new Border
            {
                Background = Brushes.White,
                Margin = new Thickness(25, 25, 25, 15),
                Padding = new Thickness(20),
                CornerRadius = new CornerRadius(12),
                Effect = new DropShadowEffect
                {
                    BlurRadius = 15,
                    ShadowDepth = 2,
                    Color = Colors.Black,
                    Opacity = 0.1
                }
            };

            StackPanel mainStack = new StackPanel();

            TextBlock title = new TextBlock
            {
                Text = "Настройки отчёта",
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 15)
            };
            mainStack.Children.Add(title);

            // Выбор типа отчёта
            StackPanel typePanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(0, 0, 0, 15)
            };

            TextBlock typeLabel = new TextBlock
            {
                Text = "Тип отчёта:",
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 10, 0),
                Width = 100
            };
            typePanel.Children.Add(typeLabel);

            ComboBox reportTypeCombo = new ComboBox
            {
                Name = "reportTypeCombo",
                Width = 250,
                Height = 30
            };
            reportTypeCombo.Items.Add("Отчет по бронированиям");
            reportTypeCombo.Items.Add("Отчет по заселениям");
            reportTypeCombo.Items.Add("Отчет по выручке");
            reportTypeCombo.Items.Add("Отчет по занятости номеров");
            reportTypeCombo.Items.Add("Отчет по клиентам");
            reportTypeCombo.SelectedIndex = 0;
            typePanel.Children.Add(reportTypeCombo);

            mainStack.Children.Add(typePanel);

            // Выбор периода
            StackPanel datePanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(0, 0, 0, 20)
            };

            TextBlock dateLabel = new TextBlock
            {
                Text = "Период:",
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 10, 0),
                Width = 100
            };
            datePanel.Children.Add(dateLabel);

            DatePicker startDatePicker = new DatePicker
            {
                Name = "startDatePicker",
                Width = 150,
                SelectedDate = DateTime.Today.AddDays(-30)
            };
            datePanel.Children.Add(startDatePicker);

            TextBlock toLabel = new TextBlock
            {
                Text = "по",
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(10, 0, 10, 0)
            };
            datePanel.Children.Add(toLabel);

            DatePicker endDatePicker = new DatePicker
            {
                Name = "endDatePicker",
                Width = 150,
                SelectedDate = DateTime.Today
            };
            datePanel.Children.Add(endDatePicker);

            mainStack.Children.Add(datePanel);

            // Панель кнопок
            StackPanel buttonPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal
            };

            Button generateButton = CreateActionButton("📊 Сформировать отчёт", "#667eea", 160, () =>
            {
                GenerateReport(reportTypeCombo, startDatePicker, endDatePicker);
            });
            buttonPanel.Children.Add(generateButton);

            mainStack.Children.Add(buttonPanel);

            panel.Child = mainStack;
            return panel;
        }

        private void GenerateReport(ComboBox reportTypeCombo, DatePicker startDatePicker, DatePicker endDatePicker)
        {
            try
            {
                string reportType = reportTypeCombo.SelectedItem?.ToString();
                DateTime startDate = startDatePicker.SelectedDate ?? DateTime.Today.AddDays(-30);
                DateTime endDate = endDatePicker.SelectedDate ?? DateTime.Today;

                if (startDate > endDate)
                {
                    MessageBox.Show("Дата начала не может быть позже даты окончания", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                DataTable reportData = null;

                switch (reportType)
                {
                    case "Отчет по бронированиям":
                        reportData = GenerateBookingsReportData(startDate, endDate);
                        break;
                    case "Отчет по заселениям":
                        reportData = GenerateCheckInsReportData(startDate, endDate);
                        break;
                    case "Отчет по выручке":
                        reportData = GenerateRevenueReportData(startDate, endDate);
                        break;
                    case "Отчет по занятости номеров":
                        reportData = GenerateOccupancyReportData(startDate, endDate);
                        break;
                    case "Отчет по клиентам":
                        reportData = GenerateClientsReportData(startDate, endDate);
                        break;
                    default:
                        MessageBox.Show("Выберите тип отчёта", "Ошибка",
                            MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                }

                if (reportData == null)
                {
                    MessageBox.Show("Ошибка при создании отчета", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // Находим DataGrid и обновляем данные
                if (contentContainer.Children[0] is Grid grid && grid.Children.Count > 1)
                {
                    if (grid.Children[1] is Border previewPanel)
                    {
                        var scrollViewer = FindVisualChild<ScrollViewer>(previewPanel);
                        if (scrollViewer != null && scrollViewer.Content is StackPanel previewStack)
                        {
                            foreach (var child in previewStack.Children)
                            {
                                if (child is DataGrid dataGrid && dataGrid.Name == "reportDataGrid")
                                {
                                    // Устанавливаем отображаемые названия колонок
                                    dataGrid.AutoGenerateColumns = true; // Включаем авто-генерацию для правильных заголовков
                                    dataGrid.ItemsSource = reportData.DefaultView;

                                    // Принудительно обновляем отображение
                                    dataGrid.UpdateLayout();

                                    break;
                                }
                            }
                        }
                    }
                }

                // Обновляем заголовок страницы
                txtPageTitle.Text = $"Отчёты - {reportType} ({startDate:dd.MM.yyyy} - {endDate:dd.MM.yyyy})";

                if (reportData.Rows.Count > 0)
                {
                    MessageBox.Show($"Отчёт сформирован успешно!\nЗаписей: {reportData.Rows.Count}", "Успех",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    MessageBox.Show($"Нет данных для отображения за выбранный период ({startDate:dd.MM.yyyy} - {endDate:dd.MM.yyyy})",
                        "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка формирования отчёта: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private T FindVisualChild<T>(DependencyObject parent) where T : DependencyObject
        {
            if (parent == null) return null;

            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                if (child != null && child is T)
                    return (T)child;

                var childItem = FindVisualChild<T>(child);
                if (childItem != null)
                    return childItem;
            }
            return null;
        }

        private string FormatColumnName(string columnName)
        {
            // Преобразуем названия колонок в читаемый формат
            string formatted = columnName
                .Replace("_руб", ", руб.")
                .Replace("_", " ")
                .Replace("ID_", "ID ")
                .Replace("Количество_", "Кол-во ")
                .Replace("_клиентов", " клиентов")
                .Replace("_номеров", " номеров")
                .Replace("_заселений", " заселений")
                .Replace("_бронирований", " бронирований")
                .Replace("Общая_", "Общая ")
                .Replace("Средний_", "Средний ")
                .Replace("Последнее_", "Последнее ")
                .Replace("Дата_", "Дата ");

            // Заглавная буква для первого символа
            if (!string.IsNullOrEmpty(formatted))
            {
                formatted = char.ToUpper(formatted[0]) + formatted.Substring(1);
            }

            return formatted;
        }

        private DataTable GenerateBookingsReportData(DateTime startDate, DateTime endDate)
        {
            try
            {
                string query = @"
            SELECT 
                o.ID_Order_int as ID_бронирования,
                o.Client_name_str as Клиент,
                r.Room_number_str as Номер,
                r.Room_type as Тип_номера,
                TO_CHAR(o.Check_in_date, 'DD.MM.YYYY') as Дата_заезда,
                TO_CHAR(o.Check_out_date, 'DD.MM.YYYY') as Дата_выезда,
                o.Order_price_int as Сумма_руб,
                o.Status as Статус,
                TO_CHAR(o.Created_date, 'DD.MM.YYYY HH24:MI') as Дата_создания
            FROM Orders o
            JOIN Room r ON o.ID_Room_int = r.ID_Room_int
            WHERE o.Created_date >= @startDate 
                AND o.Created_date <= @endDate
            ORDER BY o.Created_date DESC";

                return DBConnection.ExecuteQuery(query,
                    new NpgsqlParameter("@startDate", startDate),
                    new NpgsqlParameter("@endDate", endDate.AddDays(1).AddSeconds(-1)));
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка формирования отчёта по бронированиям: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return new DataTable();
            }
        }

        private DataTable GenerateCheckInsReportData(DateTime startDate, DateTime endDate)
        {
            try
            {
                string query = @"
            SELECT 
                TO_CHAR(DATE(o.Check_in_date), 'DD.MM.YYYY') as Дата,
                COUNT(*) as Количество_заселений,
                COUNT(DISTINCT o.ID_Client_int) as Уникальных_клиентов,
                COALESCE(SUM(o.Order_price_int), 0) as Общая_выручка_руб,
                COALESCE(AVG(o.Order_price_int), 0) as Средний_чек_руб
            FROM Orders o
            WHERE DATE(o.Check_in_date) BETWEEN @startDate AND @endDate
                AND o.Status IN ('Активен', 'Завершен')
            GROUP BY DATE(o.Check_in_date)
            ORDER BY DATE(o.Check_in_date)";

                DataTable data = DBConnection.ExecuteQuery(query,
                    new NpgsqlParameter("@startDate", startDate.Date),
                    new NpgsqlParameter("@endDate", endDate.Date.AddDays(1).AddSeconds(-1)));

                if (data.Rows.Count == 0 && data.Columns.Count > 0)
                {
                    DataRow row = data.NewRow();
                    for (int i = 0; i < data.Columns.Count; i++)
                    {
                        row[i] = 0;
                    }
                    row["Дата"] = startDate.ToString("dd.MM.yyyy");
                    data.Rows.Add(row);
                }

                return data;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка формирования отчёта по заселениям: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return new DataTable();
            }
        }

        private DataTable GenerateRevenueReportData(DateTime startDate, DateTime endDate)
        {
            try
            {
                string query = @"
            SELECT 
                TO_CHAR(DATE(o.Check_in_date), 'DD.MM.YYYY') as Дата,
                COUNT(*) as Количество_бронирований,
                COALESCE(SUM(o.Order_price_int), 0) as Выручка_руб,
                COALESCE(AVG(o.Order_price_int), 0) as Средний_чек_руб,
                COUNT(DISTINCT o.ID_Client_int) as Количество_клиентов,
                COUNT(DISTINCT o.ID_Room_int) as Количество_номеров
            FROM Orders o
            WHERE DATE(o.Check_in_date) BETWEEN @startDate AND @endDate
                AND o.Status IN ('Активен', 'Завершен')
            GROUP BY DATE(o.Check_in_date)
            ORDER BY DATE(o.Check_in_date)";

                DataTable data = DBConnection.ExecuteQuery(query,
                    new NpgsqlParameter("@startDate", startDate.Date),
                    new NpgsqlParameter("@endDate", endDate.Date.AddDays(1).AddSeconds(-1)));

                if (data.Rows.Count == 0 && data.Columns.Count > 0)
                {
                    DataRow row = data.NewRow();
                    row["Дата"] = startDate.ToString("dd.MM.yyyy");
                    row["Количество_бронирований"] = 0;
                    row["Выручка_руб"] = 0;
                    row["Средний_чек_руб"] = 0;
                    row["Количество_клиентов"] = 0;
                    row["Количество_номеров"] = 0;
                    data.Rows.Add(row);
                }

                return data;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка формирования отчёта по выручке: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return new DataTable();
            }
        }

        private DataTable GenerateOccupancyReportData(DateTime startDate, DateTime endDate)
        {
            try
            {
                string query = @"
            SELECT 
                r.Room_type as Тип_номера,
                r.Room_number_str as Номер,
                r.Capacity as Вместимость,
                r.Price_per_night as Цена_за_ночь_руб,
                COALESCE(COUNT(o.ID_Order_int), 0) as Количество_бронирований,
                COALESCE(SUM(o.Order_price_int), 0) as Общая_выручка_руб,
                CASE 
                    WHEN COUNT(o.ID_Order_int) > 0 THEN 'Занят'
                    ELSE 'Свободен'
                END as Статус
            FROM Room r
            LEFT JOIN Orders o ON r.ID_Room_int = o.ID_Room_int
                AND DATE(o.Check_in_date) BETWEEN @startDate AND @endDate
                AND o.Status IN ('Забронирован', 'Активен', 'Завершен')
            GROUP BY r.Room_type, r.Room_number_str, r.Capacity, r.Price_per_night
            ORDER BY r.Room_type, r.Room_number_str";

                return DBConnection.ExecuteQuery(query,
                    new NpgsqlParameter("@startDate", startDate.Date),
                    new NpgsqlParameter("@endDate", endDate.Date.AddDays(1).AddSeconds(-1)));
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка формирования отчёта по занятости: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return new DataTable();
            }
        }

        private DataTable GenerateClientsReportData(DateTime startDate, DateTime endDate)
        {
            try
            {
                string query = @"
            SELECT 
                c.Client_name_str as ФИО_клиента,
                c.Phone_int as Телефон,
                c.Mail_str as Email,
                TO_CHAR(c.Created_date, 'DD.MM.YYYY') as Дата_регистрации,
                COALESCE(COUNT(o.ID_Order_int), 0) as Количество_бронирований,
                COALESCE(SUM(o.Order_price_int), 0) as Общая_сумма_руб,
                CASE 
                    WHEN COALESCE(COUNT(o.ID_Order_int), 0) > 0 
                    THEN COALESCE(SUM(o.Order_price_int), 0) / COUNT(o.ID_Order_int)
                    ELSE 0
                END as Средний_чек_руб,
                CASE 
                    WHEN MAX(o.Check_in_date) IS NOT NULL 
                    THEN TO_CHAR(MAX(o.Check_in_date), 'DD.MM.YYYY')
                    ELSE 'Нет бронирований'
                END as Последнее_бронирование
            FROM Client c
            LEFT JOIN Orders o ON c.ID_Client_int = o.ID_Client_int
                AND DATE(o.Created_date) BETWEEN @startDate AND @endDate
            WHERE DATE(c.Created_date) BETWEEN @startDate AND @endDate
            GROUP BY c.Client_name_str, c.Phone_int, c.Mail_str, c.Created_date
            ORDER BY c.Created_date DESC";

                return DBConnection.ExecuteQuery(query,
                    new NpgsqlParameter("@startDate", startDate.Date),
                    new NpgsqlParameter("@endDate", endDate.Date.AddDays(1).AddSeconds(-1)));
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка формирования отчёта по клиентам: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return new DataTable();
            }
        }

        private void ExportReportToPDFFromDataGrid()
        {
            try
            {
                // Ищем DataGrid с отчетом
                DataTable reportData = null;
                string reportType = "";
                string periodText = "";

                if (contentContainer.Children[0] is Grid grid && grid.Children.Count > 1)
                {
                    if (grid.Children[1] is Border previewPanel)
                    {
                        var scrollViewer = FindVisualChild<ScrollViewer>(previewPanel);
                        if (scrollViewer != null && scrollViewer.Content is StackPanel previewStack)
                        {
                            foreach (var child in previewStack.Children)
                            {
                                if (child is DataGrid dg && dg.Name == "reportDataGrid")
                                {
                                    if (dg.ItemsSource is DataView dataView && dataView.Table != null)
                                    {
                                        reportData = dataView.Table;
                                    }
                                    break;
                                }
                            }
                        }
                    }
                }

                if (reportData == null || reportData.Rows.Count == 0)
                {
                    MessageBox.Show("Нет данных для экспорта. Сначала сформируйте отчет.", "Информация",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                // Получаем информацию о типе отчета и периоде из заголовка
                string titleText = txtPageTitle.Text;
                reportType = "Отчет";
                periodText = "";

                if (titleText.Contains(" - "))
                {
                    var parts = titleText.Split(new[] { " - " }, StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length >= 2)
                    {
                        reportType = parts[1].Split('(')[0].Trim();
                        if (titleText.Contains('(') && titleText.Contains(')'))
                        {
                            int start = titleText.IndexOf('(') + 1;
                            int end = titleText.IndexOf(')');
                            if (end > start)
                            {
                                periodText = titleText.Substring(start, end - start);
                            }
                        }
                    }
                }

                // Запрашиваем у пользователя место сохранения файла
                SaveFileDialog saveFileDialog = new SaveFileDialog
                {
                    Filter = "PDF файлы (*.pdf)|*.pdf",
                    FileName = $"{reportType.Replace(" ", "_")}_{DateTime.Now:yyyyMMdd_HHmmss}.pdf",
                    Title = "Сохранить отчет как PDF",
                    DefaultExt = ".pdf"
                };

                if (saveFileDialog.ShowDialog() == true)
                {
                    // Устанавливаем кодировку для поддержки кириллицы
                    Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
                    string ttf = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "ARIAL.TTF");
                    BaseFont baseFont = BaseFont.CreateFont(ttf, BaseFont.IDENTITY_H, BaseFont.NOT_EMBEDDED);

                    // Создаем шрифты с поддержкой кириллицы
                    Font titleFont = new Font(baseFont, 18, Font.BOLD);
                    Font headerFont = new Font(baseFont, 10, Font.BOLD);
                    Font dataFont = new Font(baseFont, 9, Font.NORMAL);
                    Font infoFont = new Font(baseFont, 10, Font.NORMAL);

                    // Создаем документ PDF
                    Document document = new Document(PageSize.A4.Rotate(), 40, 40, 40, 40);
                    PdfWriter writer = PdfWriter.GetInstance(document, new FileStream(saveFileDialog.FileName, FileMode.Create));

                    document.Open();

                    // Добавляем шапку отчета (как в реальных предприятиях)
                    // Логотип и заголовок
                    PdfPTable headerTable = new PdfPTable(2);
                    headerTable.WidthPercentage = 100;
                    headerTable.SetWidths(new float[] { 1, 3 });

                    // Левая часть - логотип (можно заменить на изображение)
                    PdfPCell logoCell = new PdfPCell(new Phrase("🏨", titleFont));
                    logoCell.HorizontalAlignment = Element.ALIGN_CENTER;
                    logoCell.VerticalAlignment = Element.ALIGN_MIDDLE;
                    logoCell.Border = Rectangle.NO_BORDER;
                    logoCell.Padding = 10;
                    headerTable.AddCell(logoCell);

                    // Правая часть - заголовок и информация
                    PdfPCell titleCell = new PdfPCell();
                    titleCell.Border = Rectangle.NO_BORDER;
                    titleCell.Padding = 5;

                    Paragraph hotelTitle = new Paragraph("ОТЕЛЬ 'ПРЕСТИЖ'", titleFont);
                    hotelTitle.Alignment = Element.ALIGN_CENTER;
                    titleCell.AddElement(hotelTitle);

                    Paragraph reportTitle = new Paragraph(reportType, new Font(baseFont, 14, Font.BOLD));
                    reportTitle.Alignment = Element.ALIGN_CENTER;
                    reportTitle.SpacingAfter = 10;
                    titleCell.AddElement(reportTitle);

                    if (!string.IsNullOrEmpty(periodText))
                    {
                        Paragraph periodParagraph = new Paragraph($"Период: {periodText}", infoFont);
                        periodParagraph.Alignment = Element.ALIGN_CENTER;
                        titleCell.AddElement(periodParagraph);
                    }

                    Paragraph creationDate = new Paragraph($"Дата формирования: {DateTime.Now:dd.MM.yyyy HH:mm}", infoFont);
                    creationDate.Alignment = Element.ALIGN_CENTER;
                    creationDate.SpacingAfter = 5;
                    titleCell.AddElement(creationDate);

                    headerTable.AddCell(titleCell);
                    document.Add(headerTable);

                    // Добавляем разделитель
                    document.Add(new Paragraph(new Chunk(new iTextSharp.text.pdf.draw.LineSeparator(1, 100, BaseColor.Gray, Element.ALIGN_CENTER, 1))));
                    document.Add(new Paragraph(" "));

                    // Создаем таблицу с данными
                    PdfPTable table = new PdfPTable(reportData.Columns.Count);
                    table.WidthPercentage = 100;
                    table.SpacingBefore = 10;
                    table.SetWidths(CalculateColumnWidths(reportData));

                    // Добавляем заголовки столбцов
                    foreach (DataColumn column in reportData.Columns)
                    {
                        string displayName = FormatColumnName(column.ColumnName);
                        PdfPCell cell = new PdfPCell(new Phrase(displayName, headerFont));
                        cell.BackgroundColor = new BaseColor(66, 153, 225); // Синий цвет
                        cell.HorizontalAlignment = Element.ALIGN_CENTER;
                        cell.VerticalAlignment = Element.ALIGN_MIDDLE;
                        cell.Padding = 8;
                        cell.MinimumHeight = 25;
                        table.AddCell(cell);
                    }

                    // Добавляем данные
                    bool alternate = false;
                    foreach (DataRow row in reportData.Rows)
                    {
                        foreach (DataColumn column in reportData.Columns)
                        {
                            string cellValue = row[column].ToString();

                            // Форматирование числовых значений
                            if (column.ColumnName.Contains("руб") || column.ColumnName.Contains("Сумма") ||
                                column.ColumnName.Contains("Цена") || column.ColumnName.Contains("Выручка"))
                            {
                                if (decimal.TryParse(cellValue, out decimal numericValue))
                                {
                                    cellValue = numericValue.ToString("N2") + " руб.";
                                }
                            }

                            PdfPCell cell = new PdfPCell(new Phrase(cellValue, dataFont));
                            cell.HorizontalAlignment = Element.ALIGN_CENTER;
                            cell.VerticalAlignment = Element.ALIGN_MIDDLE;
                            cell.Padding = 6;
                            cell.MinimumHeight = 22;

                            // Чередование цвета строк
                            if (alternate)
                            {
                                cell.BackgroundColor = new BaseColor(248, 250, 252); // Светло-серый
                            }

                            table.AddCell(cell);
                        }
                        alternate = !alternate;
                    }

                    document.Add(table);

                    // Добавляем итоговую статистику
                    document.Add(new Paragraph("\n"));

                    PdfPTable summaryTable = new PdfPTable(1);
                    summaryTable.WidthPercentage = 100;
                    summaryTable.SpacingBefore = 10;

                    PdfPCell summaryCell = new PdfPCell();
                    summaryCell.Border = Rectangle.TOP_BORDER;
                    summaryCell.Padding = 8;

                    Paragraph summary = new Paragraph($"Всего записей: {reportData.Rows.Count}", new Font(baseFont, 10, Font.BOLD));
                    summary.Alignment = Element.ALIGN_RIGHT;
                    summaryCell.AddElement(summary);

                    // Добавляем подпись
                    Paragraph signature = new Paragraph("\n\n_________________________\n" +
                                                      "Подпись ответственного лица",
                                                      new Font(baseFont, 9, Font.NORMAL));
                    signature.Alignment = Element.ALIGN_LEFT;
                    summaryCell.AddElement(signature);

                    // Добавляем печать
                    Paragraph stamp = new Paragraph("М.П.",
                                                   new Font(baseFont, 9, Font.ITALIC));
                    stamp.Alignment = Element.ALIGN_RIGHT;
                    summaryCell.AddElement(stamp);

                    summaryTable.AddCell(summaryCell);
                    document.Add(summaryTable);

                    document.Close();

                    MessageBox.Show($"Отчет успешно сохранен:\n{saveFileDialog.FileName}", "Успех",
                        MessageBoxButton.OK, MessageBoxImage.Information);

                    // Открываем PDF
                    try
                    {
                        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(saveFileDialog.FileName)
                        {
                            UseShellExecute = true
                        });
                    }
                    catch (Exception ex)
                    {
                        // Игнорируем ошибку открытия файла
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка экспорта в PDF: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private float[] CalculateColumnWidths(DataTable dataTable)
        {
            // Рассчитываем ширины колонок на основе содержимого
            float[] widths = new float[dataTable.Columns.Count];
            float totalWidth = 100f;

            // Базовая ширина для каждой колонки
            float baseWidth = totalWidth / dataTable.Columns.Count;

            for (int i = 0; i < dataTable.Columns.Count; i++)
            {
                string columnName = dataTable.Columns[i].ColumnName;

                // Увеличиваем ширину для длинных названий колонок
                if (columnName.Length > 15)
                {
                    widths[i] = baseWidth * 1.5f;
                }
                else if (columnName.Contains("ФИО") || columnName.Contains("Клиент") || columnName.Contains("Email"))
                {
                    widths[i] = baseWidth * 1.3f;
                }
                else
                {
                    widths[i] = baseWidth;
                }
            }

            // Нормализуем ширины
            float sum = widths.Sum();
            for (int i = 0; i < widths.Length; i++)
            {
                widths[i] = (widths[i] / sum) * totalWidth;
            }

            return widths;
        }

        private void ExportToCSVFromDataGrid()
        {
            try
            {
                // Ищем DataGrid с отчетом
                DataTable reportData = null;
                string reportType = "";

                if (contentContainer.Children[0] is Grid grid && grid.Children.Count > 1)
                {
                    if (grid.Children[1] is Border previewPanel)
                    {
                        var scrollViewer = FindVisualChild<ScrollViewer>(previewPanel);
                        if (scrollViewer != null && scrollViewer.Content is StackPanel previewStack)
                        {
                            foreach (var child in previewStack.Children)
                            {
                                if (child is DataGrid dg && dg.Name == "reportDataGrid")
                                {
                                    if (dg.ItemsSource is DataView dataView && dataView.Table != null)
                                    {
                                        reportData = dataView.Table;
                                    }
                                    break;
                                }
                            }
                        }
                    }
                }

                if (reportData == null || reportData.Rows.Count == 0)
                {
                    MessageBox.Show("Нет данных для экспорта. Сначала сформируйте отчет.", "Информация",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                // Получаем информацию о типе отчета из заголовка
                string titleText = txtPageTitle.Text;
                reportType = "Отчет";

                if (titleText.Contains(" - "))
                {
                    var parts = titleText.Split(new[] { " - " }, StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length >= 2)
                    {
                        reportType = parts[1].Split('(')[0].Trim();
                    }
                }

                SaveFileDialog saveFileDialog = new SaveFileDialog
                {
                    Filter = "CSV файлы (*.csv)|*.csv|Все файлы (*.*)|*.*",
                    FileName = $"{reportType.Replace(" ", "_")}_{DateTime.Now:yyyyMMdd_HHmmss}.csv",
                    Title = "Сохранить отчет как CSV",
                    DefaultExt = ".csv"
                };

                if (saveFileDialog.ShowDialog() == true)
                {
                    string filePath = saveFileDialog.FileName;

                    // Экспорт в CSV с улучшенным форматированием
                    ExportDataTableToCSV(reportData, filePath, reportType);

                    MessageBox.Show($"Отчет успешно сохранен в CSV:\n{filePath}", "Успех",
                        MessageBoxButton.OK, MessageBoxImage.Information);

                    // Открываем файл
                    try
                    {
                        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(filePath)
                        {
                            UseShellExecute = true
                        });
                    }
                    catch (Exception ex)
                    {
                        // Игнорируем ошибку открытия файла
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка экспорта в CSV: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ExportDataTableToCSV(DataTable dataTable, string filePath, string reportType)
        {
            try
            {
                using (StreamWriter writer = new StreamWriter(filePath, false, Encoding.UTF8))
                {
                    // Записываем заголовок отчета (как в реальных предприятиях)
                    writer.WriteLine($"Отчет: {reportType}");
                    writer.WriteLine($"Отель: 'Престиж'");
                    writer.WriteLine($"Дата формирования: {DateTime.Now:dd.MM.yyyy HH:mm}");
                    writer.WriteLine($"Всего записей: {dataTable.Rows.Count}");
                    writer.WriteLine(); // Пустая строка

                    // Записываем заголовки столбцов
                    List<string> headers = new List<string>();
                    for (int i = 0; i < dataTable.Columns.Count; i++)
                    {
                        string columnName = FormatColumnName(dataTable.Columns[i].ColumnName);
                        headers.Add(EscapeCSV(columnName));
                    }
                    writer.WriteLine(string.Join(";", headers));

                    // Записываем данные
                    foreach (DataRow row in dataTable.Rows)
                    {
                        List<string> values = new List<string>();
                        for (int i = 0; i < dataTable.Columns.Count; i++)
                        {
                            string cellValue = row[i].ToString();

                            // Форматирование числовых значений
                            if (dataTable.Columns[i].ColumnName.Contains("руб") ||
                                dataTable.Columns[i].ColumnName.Contains("Сумма") ||
                                dataTable.Columns[i].ColumnName.Contains("Цена") ||
                                dataTable.Columns[i].ColumnName.Contains("Выручка"))
                            {
                                if (decimal.TryParse(cellValue, out decimal numericValue))
                                {
                                    cellValue = numericValue.ToString("N2") + " руб.";
                                }
                            }

                            values.Add(EscapeCSV(cellValue));
                        }
                        writer.WriteLine(string.Join(";", values));
                    }

                    // Добавляем разделитель и подпись
                    writer.WriteLine();
                    writer.WriteLine("________________________________");
                    writer.WriteLine("Подпись ответственного лица: __________");
                    writer.WriteLine("М.П.");
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Ошибка при сохранении CSV: {ex.Message}", ex);
            }
        }

        private string EscapeCSV(string value)
        {
            if (string.IsNullOrEmpty(value))
                return "";

            // Если значение содержит точку с запятой, кавычки или перевод строки, обрамляем кавычками
            if (value.Contains(";") || value.Contains("\"") || value.Contains("\n") || value.Contains("\r"))
            {
                return "\"" + value.Replace("\"", "\"\"") + "\"";
            }

            return value;
        }

        #endregion

        #region Вспомогательные методы

        private void SearchInCurrentSection(string searchText)
        {
            if (string.IsNullOrWhiteSpace(searchText) || currentDataGrid == null)
            {
                return;
            }

            if (currentDataGrid.ItemsSource is DataView dataView)
            {
                try
                {
                    string filter = "";

                    switch (currentSection)
                    {
                        case "rooms":
                            filter = $"Room_number_str LIKE '%{searchText}%' OR Room_type LIKE '%{searchText}%'";
                            break;
                        case "bookings":
                            filter = $"Client_name_str LIKE '%{searchText}%' OR Room_number_str LIKE '%{searchText}%'";
                            break;
                        case "clients":
                            filter = $"Client_name_str LIKE '%{searchText}%' OR Mail_str LIKE '%{searchText}%'";
                            break;
                        case "services":
                            filter = $"Service_name_str LIKE '%{searchText}%'";
                            break;
                        case "employees":
                            filter = $"Employee_name_str LIKE '%{searchText}%' OR Post_str LIKE '%{searchText}%'";
                            break;
                    }

                    dataView.RowFilter = filter;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Ошибка поиска: {ex.Message}");
                }
            }
        }

        #endregion

        #region Управление учетными записями

        private void ShowUserAccountsManagement()
        {
            currentSection = "useraccounts";
            txtPageTitle.Text = "Управление учетными записями";
            contentContainer.Children.Clear();

            Grid grid = new Grid();
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            // Панель управления
            Border controlPanel = new Border
            {
                Background = Brushes.White,
                Margin = new Thickness(25, 25, 25, 15),
                Padding = new Thickness(20),
                CornerRadius = new CornerRadius(12),
                Effect = new DropShadowEffect
                {
                    BlurRadius = 15,
                    ShadowDepth = 2,
                    Color = Colors.Black,
                    Opacity = 0.1
                }
            };

            StackPanel controlStack = new StackPanel
            {
                Orientation = Orientation.Horizontal
            };

            Button addAccountButton = CreateActionButton("👤 Добавить учетную запись", "#48bb78", 160, AddNewAccount);
            controlStack.Children.Add(addAccountButton);

            Button editAccountButton = CreateActionButton("✏️ Редактировать", "#ed8936", 120, EditSelectedAccount);
            controlStack.Children.Add(editAccountButton);

            Button toggleActiveButton = CreateActionButton("🔄 Включить/Выключить", "#667eea", 150, ToggleActiveAccount);
            controlStack.Children.Add(toggleActiveButton);

            Button resetPasswordButton = CreateActionButton("🔐 Сбросить пароль", "#9f7aea", 140, ResetPassword);
            controlStack.Children.Add(resetPasswordButton);

            controlPanel.Child = controlStack;
            Grid.SetRow(controlPanel, 0);
            grid.Children.Add(controlPanel);

            // Таблица учетных записей
            Border tableBorder = new Border
            {
                Background = Brushes.White,
                Margin = new Thickness(25, 0, 25, 25),
                CornerRadius = new CornerRadius(12),
                Effect = new DropShadowEffect
                {
                    BlurRadius = 15,
                    ShadowDepth = 2,
                    Color = Colors.Black,
                    Opacity = 0.1
                }
            };

            DataGrid accountsGrid = new DataGrid
            {
                Style = (Style)FindResource("CustomDataGridStyle"),
                Margin = new Thickness(1),
                AutoGenerateColumns = false,
                SelectionMode = DataGridSelectionMode.Single,
                IsReadOnly = true
            };

            // Настраиваем колонки
            accountsGrid.Columns.Add(new DataGridTextColumn
            {
                Header = "ID",
                Binding = new System.Windows.Data.Binding("[ID_User]"),
                Width = 60
            });

            accountsGrid.Columns.Add(new DataGridTextColumn
            {
                Header = "Логин",
                Binding = new System.Windows.Data.Binding("[Login]"),
                Width = 150
            });

            accountsGrid.Columns.Add(new DataGridTextColumn
            {
                Header = "Роль",
                Binding = new System.Windows.Data.Binding("[Account_type]"),
                Width = 120
            });

            accountsGrid.Columns.Add(new DataGridTextColumn
            {
                Header = "Сотрудник",
                Binding = new System.Windows.Data.Binding("[Employee_name]"),
                Width = 200
            });

            accountsGrid.Columns.Add(new DataGridTextColumn
            {
                Header = "Активен",
                Binding = new System.Windows.Data.Binding("[Is_Active]"),
                Width = 80
            });

            accountsGrid.Columns.Add(new DataGridTextColumn
            {
                Header = "Дата создания",
                Binding = new System.Windows.Data.Binding("[Created_date]"),
                Width = 150
            });

            // Загрузка данных
            try
            {
                string query = @"
            SELECT u.*, 
                   COALESCE(e.Employee_name_str, 'Не привязан') as Employee_name,
                   TO_CHAR(u.Created_date, 'DD.MM.YYYY HH24:MI') as Created_date
            FROM UserAccounts u
            LEFT JOIN Employee e ON u.ID_Employee_int = e.ID_Employee_int
            ORDER BY u.ID_User";

                DataTable accounts = DBConnection.ExecuteQuery(query);
                accountsGrid.ItemsSource = accounts.DefaultView;
                currentDataGrid = accountsGrid;
            }
            catch (Exception ex)
            {
                accountsGrid.ItemsSource = null;
                accountsGrid.Visibility = Visibility.Collapsed;

                TextBlock errorText = new TextBlock
                {
                    Text = $"Ошибка загрузки учетных записей: {ex.Message}",
                    Foreground = Brushes.Red,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(20)
                };
                tableBorder.Child = errorText;
            }

            tableBorder.Child = accountsGrid;
            Grid.SetRow(tableBorder, 1);
            grid.Children.Add(tableBorder);

            contentContainer.Children.Add(grid);
        }

        private void AddNewAccount()
        {
            AccountManagementWindow accountWindow = new AccountManagementWindow();
            if (accountWindow.ShowDialog() == true)
            {
                ShowUserAccountsManagement();
            }
        }

        private void EditSelectedAccount()
        {
            if (currentDataGrid?.SelectedItem != null)
            {
                DataRowView row = (DataRowView)currentDataGrid.SelectedItem;
                int accountId = Convert.ToInt32(row["ID_User"]);

                AccountManagementWindow accountWindow = new AccountManagementWindow(accountId);
                if (accountWindow.ShowDialog() == true)
                {
                    ShowUserAccountsManagement();
                }
            }
            else
            {
                MessageBox.Show("Выберите учетную запись для редактирования", "Информация",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void ToggleActiveAccount()
        {
            if (currentDataGrid?.SelectedItem != null)
            {
                DataRowView row = (DataRowView)currentDataGrid.SelectedItem;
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
                            ShowUserAccountsManagement(); // Перезагружаем список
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

        private void ResetPassword()
        {
            if (currentDataGrid?.SelectedItem != null)
            {
                DataRowView row = (DataRowView)currentDataGrid.SelectedItem;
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

        #endregion
    }
}