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
using System.Windows.Controls.Primitives;
using static HotelManagement.BookingManagementWindow;

namespace HotelManagement
{
    public partial class ClientMainWindow : Window
    {
        private DispatcherTimer clockTimer;
        private DateTime currentCalendarMonth = DateTime.Now;
        private List<RoomData> roomsList = new List<RoomData>();

        public ClientMainWindow()
        {
            InitializeComponent();
            InitializeClientDashboard();
        }

        private void InitializeClientDashboard()
        {
            // Загрузка информации клиента
            if (UserSession.CurrentUser != null)
            {
                txtClientName.Text = UserSession.CurrentUser.Name;
            }

            // Настройка таймера для часов
            clockTimer = new DispatcherTimer();
            clockTimer.Interval = TimeSpan.FromSeconds(1);
            clockTimer.Tick += ClockTimer_Tick;
            clockTimer.Start();

            // Показать главную страницу
            ShowDashboard();
        }

        private void ClockTimer_Tick(object sender, EventArgs e)
        {
            DateTime now = DateTime.Now;
            txtCurrentTime.Text = now.ToString("HH:mm");
            txtCurrentDate.Text = now.ToString("dd.MM.yyyy");
        }

        #region Навигация

        private void btnDashboard_Click(object sender, RoutedEventArgs e)
        {
            ShowDashboard();
        }

        private void btnRooms_Click(object sender, RoutedEventArgs e)
        {
            ShowRooms();
        }

        private void btnMyBookings_Click(object sender, RoutedEventArgs e)
        {
            ShowMyBookings();
        }

        private void btnCalendar_Click(object sender, RoutedEventArgs e)
        {
            ShowCalendar();
        }

        private void btnServices_Click(object sender, RoutedEventArgs e)
        {
            ShowServices();
        }

        private void btnProfile_Click(object sender, RoutedEventArgs e)
        {
            ShowProfile();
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

        #endregion

        #region Страницы

        private void ShowDashboard()
        {
            txtPageTitle.Text = "Главная";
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

            // Приветствие
            Border welcomeCard = CreateWelcomeCard();
            mainPanel.Children.Add(welcomeCard);

            // Доступные номера
            mainPanel.Children.Add(CreateAvailableRoomsSection());

            scrollViewer.Content = mainPanel;
            contentContainer.Children.Add(scrollViewer);
        }

        private Border CreateWelcomeCard()
        {
            Border card = new Border
            {
                Style = (Style)FindResource("RoomCard"),
                Background = new LinearGradientBrush(
                    Color.FromRgb(102, 126, 234),
                    Color.FromRgb(118, 75, 162),
                    45)
            };

            StackPanel panel = new StackPanel();

            TextBlock welcomeText = new TextBlock
            {
                Text = "Добро пожаловать в отель Престиж!",
                FontSize = 22,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White,
                Margin = new Thickness(0, 0, 0, 10)
            };
            panel.Children.Add(welcomeText);

            TextBlock description = new TextBlock
            {
                Text = "Мы рады приветствовать вас в нашем отеле. Здесь вы можете бронировать номера, просматривать свои бронирования и пользоваться услугами отеля.",
                FontSize = 14,
                Foreground = Brushes.White,
                TextWrapping = TextWrapping.Wrap,
                Opacity = 0.9
            };
            panel.Children.Add(description);

            card.Child = panel;
            return card;
        }

        private UIElement CreateAvailableRoomsSection()
        {
            Border section = new Border
            {
                Style = (Style)FindResource("RoomCard"),
                Margin = new Thickness(0, 20, 0, 0)
            };

            StackPanel panel = new StackPanel();

            TextBlock sectionTitle = new TextBlock
            {
                Text = "Доступные номера",
                FontSize = 18,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 15)
            };
            panel.Children.Add(sectionTitle);

            try
            {
                string query = @"
                    SELECT * FROM Room 
                    WHERE Status = 'Свободен'
                    ORDER BY Price_per_night
                    LIMIT 6";

                DataTable rooms = DBConnection.ExecuteQuery(query);

                if (rooms.Rows.Count > 0)
                {
                    WrapPanel roomsPanel = new WrapPanel
                    {
                        Orientation = Orientation.Horizontal
                    };

                    foreach (DataRow row in rooms.Rows)
                    {
                        Border roomCard = CreateRoomCard(row);
                        roomsPanel.Children.Add(roomCard);
                    }

                    panel.Children.Add(roomsPanel);

                    // Кнопка "Посмотреть все"
                    Button viewAllButton = new Button
                    {
                        Content = "Посмотреть все номера",
                        Style = (Style)FindResource("ActionButton"),
                        Margin = new Thickness(0, 15, 0, 0),
                        HorizontalAlignment = HorizontalAlignment.Center,
                        Width = 200
                    };
                    viewAllButton.Click += (s, e) => ShowRooms();
                    panel.Children.Add(viewAllButton);
                }
                else
                {
                    panel.Children.Add(new TextBlock
                    {
                        Text = "В данный момент нет доступных номеров",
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
                    Text = $"Ошибка загрузки номеров: {ex.Message}",
                    Foreground = Brushes.Red,
                    Margin = new Thickness(0, 10, 0, 0)
                });
            }

            section.Child = panel;
            return section;
        }

        private Border CreateRoomCard(DataRow row)
        {
            Border card = new Border
            {
                Background = Brushes.White,
                CornerRadius = new CornerRadius(10),
                Margin = new Thickness(5),
                Width = 250,
                BorderBrush = Brushes.LightGray,
                BorderThickness = new Thickness(1)
            };

            StackPanel panel = new StackPanel();

            // Изображение номера (заглушка)
            Border imageBorder = new Border
            {
                Height = 150,
                Background = new LinearGradientBrush(
                    Color.FromRgb(226, 232, 240),
                    Color.FromRgb(203, 213, 224),
                    45),
                CornerRadius = new CornerRadius(10, 10, 0, 0)
            };

            TextBlock roomIcon = new TextBlock
            {
                Text = "🏨",
                FontSize = 40,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            imageBorder.Child = roomIcon;

            panel.Children.Add(imageBorder);

            // Информация о номере
            StackPanel infoPanel = new StackPanel
            {
                Margin = new Thickness(15, 10, 15, 15)
            };

            TextBlock roomNumber = new TextBlock
            {
                Text = $"Номер {row["Room_number_str"]}",
                FontSize = 16,
                FontWeight = FontWeights.Bold
            };
            infoPanel.Children.Add(roomNumber);

            TextBlock roomType = new TextBlock
            {
                Text = row["Room_type"].ToString(),
                FontSize = 14,
                Foreground = Brushes.Gray,
                Margin = new Thickness(0, 2, 0, 0)
            };
            infoPanel.Children.Add(roomType);

            TextBlock price = new TextBlock
            {
                Text = $"{Convert.ToDecimal(row["Price_per_night"]):N0} ₽ / ночь",
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(72, 187, 120)),
                Margin = new Thickness(0, 10, 0, 0)
            };
            infoPanel.Children.Add(price);

            TextBlock capacity = new TextBlock
            {
                Text = $"Вместимость: {row["Capacity"]} чел.",
                FontSize = 12,
                Foreground = Brushes.Gray,
                Margin = new Thickness(0, 5, 0, 0)
            };
            infoPanel.Children.Add(capacity);

            Button bookButton = new Button
            {
                Content = "Забронировать",
                Style = (Style)FindResource("ActionButton"),
                Margin = new Thickness(0, 10, 0, 0),
                Tag = row["ID_Room_int"],
                Height = 30
            };
            bookButton.Click += (s, e) =>
            {
                int roomId = Convert.ToInt32(((Button)s).Tag);
                BookRoom(roomId);
            };
            infoPanel.Children.Add(bookButton);

            panel.Children.Add(infoPanel);
            card.Child = panel;

            return card;
        }

        private void BookRoom(int roomId)
        {
            if (UserSession.CurrentUser?.ClientId == null || UserSession.CurrentUser.ClientId == 0)
            {
                MessageBox.Show("Для бронирования необходимо войти в систему как зарегистрированный клиент",
                    "Требуется авторизация", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Загружаем данные о номере из базы
            try
            {
                string query = "SELECT Room_number_str FROM Room WHERE ID_Room_int = @roomId";
                DataTable roomData = DBConnection.ExecuteQuery(query,
                    new NpgsqlParameter("@roomId", roomId));

                if (roomData.Rows.Count > 0)
                {
                    string roomNumber = roomData.Rows[0]["Room_number_str"].ToString();
                    Console.WriteLine($"Открытие окна бронирования для комнаты: {roomNumber}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка при подготовке бронирования: {ex.Message}");
            }

            BookingManagementWindow bookingWindow = new BookingManagementWindow(0, true);
            bookingWindow.Owner = this;
            bookingWindow.ShowDialog();

            // Обновляем список бронирований после закрытия окна
            ShowMyBookings();
        }

        private void ShowRooms()
        {
            txtPageTitle.Text = "Номера";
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

            // Фильтры
            Border filterPanel = CreateRoomFilters();
            mainPanel.Children.Add(filterPanel);

            // Список номеров
            try
            {
                string query = @"
                    SELECT * FROM Room 
                    WHERE Status = 'Свободен'
                    ORDER BY Price_per_night";

                DataTable rooms = DBConnection.ExecuteQuery(query);

                if (rooms.Rows.Count > 0)
                {
                    WrapPanel roomsPanel = new WrapPanel
                    {
                        Orientation = Orientation.Horizontal,
                        Margin = new Thickness(0, 20, 0, 0)
                    };

                    foreach (DataRow row in rooms.Rows)
                    {
                        Border roomCard = CreateRoomCard(row);
                        roomsPanel.Children.Add(roomCard);
                    }

                    mainPanel.Children.Add(roomsPanel);
                }
                else
                {
                    mainPanel.Children.Add(new TextBlock
                    {
                        Text = "В данный момент нет доступных номеров",
                        FontStyle = FontStyles.Italic,
                        Foreground = Brushes.Gray,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        Margin = new Thickness(0, 50, 0, 50),
                        FontSize = 16
                    });
                }
            }
            catch (Exception ex)
            {
                mainPanel.Children.Add(new TextBlock
                {
                    Text = $"Ошибка загрузки номеров: {ex.Message}",
                    Foreground = Brushes.Red,
                    Margin = new Thickness(0, 20, 0, 0)
                });
            }

            scrollViewer.Content = mainPanel;
            contentContainer.Children.Add(scrollViewer);
        }

        private Border CreateRoomFilters()
        {
            Border panel = new Border
            {
                Style = (Style)FindResource("RoomCard")
            };

            StackPanel stack = new StackPanel();

            TextBlock title = new TextBlock
            {
                Text = "Фильтры",
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 15)
            };
            stack.Children.Add(title);

            Grid grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition());
            grid.ColumnDefinitions.Add(new ColumnDefinition());
            grid.RowDefinitions.Add(new RowDefinition());
            grid.RowDefinitions.Add(new RowDefinition());
            grid.RowDefinitions.Add(new RowDefinition());

            // Тип номера
            StackPanel typePanel = new StackPanel
            {
                Margin = new Thickness(0, 0, 10, 10)
            };
            TextBlock typeLabel = new TextBlock
            {
                Text = "Тип номера",
                FontSize = 14
            };
            typePanel.Children.Add(typeLabel);

            ComboBox typeCombo = new ComboBox
            {
                Margin = new Thickness(0, 5, 0, 0)
            };
            typeCombo.Items.Add("Все типы");
            typeCombo.Items.Add("Стандарт");
            typeCombo.Items.Add("Люкс");
            typeCombo.Items.Add("Президентский");
            typeCombo.SelectedIndex = 0;
            typePanel.Children.Add(typeCombo);

            Grid.SetRow(typePanel, 0);
            Grid.SetColumn(typePanel, 0);
            grid.Children.Add(typePanel);

            // Вместимость
            StackPanel capacityPanel = new StackPanel
            {
                Margin = new Thickness(10, 0, 0, 10)
            };
            TextBlock capacityLabel = new TextBlock
            {
                Text = "Вместимость",
                FontSize = 14
            };
            capacityPanel.Children.Add(capacityLabel);

            ComboBox capacityCombo = new ComboBox
            {
                Margin = new Thickness(0, 5, 0, 0)
            };
            capacityCombo.Items.Add("Любая");
            capacityCombo.Items.Add("1 чел.");
            capacityCombo.Items.Add("2 чел.");
            capacityCombo.Items.Add("3 чел.");
            capacityCombo.Items.Add("4+ чел.");
            capacityCombo.SelectedIndex = 0;
            capacityPanel.Children.Add(capacityCombo);

            Grid.SetRow(capacityPanel, 0);
            Grid.SetColumn(capacityPanel, 1);
            grid.Children.Add(capacityPanel);

            // Цена
            StackPanel pricePanel = new StackPanel
            {
                Margin = new Thickness(0, 0, 10, 10)
            };
            TextBlock priceLabel = new TextBlock
            {
                Text = "Цена до (₽)",
                FontSize = 14
            };
            pricePanel.Children.Add(priceLabel);

            TextBox priceText = new TextBox
            {
                Margin = new Thickness(0, 5, 0, 0)
            };
            pricePanel.Children.Add(priceText);

            Grid.SetRow(pricePanel, 1);
            Grid.SetColumn(pricePanel, 0);
            grid.Children.Add(pricePanel);

            // Кнопка фильтра
            Button filterButton = new Button
            {
                Content = "Применить фильтры",
                Style = (Style)FindResource("ActionButton"),
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 15, 0, 0),
                Width = 150
            };
            Grid.SetRow(filterButton, 2);
            Grid.SetColumnSpan(filterButton, 2);
            grid.Children.Add(filterButton);

            stack.Children.Add(grid);
            panel.Child = stack;

            return panel;
        }

        private void ShowMyBookings()
        {
            txtPageTitle.Text = "Мои бронирования";
            contentContainer.Children.Clear();

            if (UserSession.CurrentUser?.ClientId == null || UserSession.CurrentUser.ClientId == 0)
            {
                ShowNotAuthorizedMessage();
                return;
            }

            Grid grid = new Grid();

            try
            {
                string query = @"
            SELECT 
                o.ID_Order_int,
                r.Room_number_str,
                r.Room_type,
                o.Check_in_date,
                o.Check_out_date,
                o.Order_price_int,
                o.Status,
                o.Created_date
            FROM Orders o
            JOIN Room r ON o.ID_Room_int = r.ID_Room_int
            WHERE o.ID_Client_int = @clientId
            ORDER BY o.Created_date DESC";

                DataTable bookings = DBConnection.ExecuteQuery(query,
                    new NpgsqlParameter("@clientId", UserSession.CurrentUser.ClientId));

                // Создаем DataGrid с ручной настройкой столбцов
                DataGrid dataGrid = new DataGrid
                {
                    AutoGenerateColumns = false,
                    CanUserAddRows = false,
                    CanUserDeleteRows = false,
                    IsReadOnly = true,
                    Margin = new Thickness(25),
                    FontSize = 12,
                    RowHeight = 35,
                    ColumnWidth = new DataGridLength(1, DataGridLengthUnitType.Star)
                };

                // Настраиваем стиль DataGrid
                Style dataGridStyle = new Style(typeof(DataGrid));
                dataGridStyle.Setters.Add(new Setter(DataGrid.BackgroundProperty, Brushes.White));
                dataGridStyle.Setters.Add(new Setter(DataGrid.BorderBrushProperty, Brushes.LightGray));
                dataGridStyle.Setters.Add(new Setter(DataGrid.BorderThicknessProperty, new Thickness(1)));
                dataGridStyle.Setters.Add(new Setter(DataGrid.GridLinesVisibilityProperty, DataGridGridLinesVisibility.Horizontal));

                // Стиль для заголовков столбцов
                Style columnHeaderStyle = new Style(typeof(DataGridColumnHeader));
                columnHeaderStyle.Setters.Add(new Setter(BackgroundProperty, new SolidColorBrush(Color.FromRgb(66, 153, 225))));
                columnHeaderStyle.Setters.Add(new Setter(ForegroundProperty, Brushes.White));
                columnHeaderStyle.Setters.Add(new Setter(FontWeightProperty, FontWeights.Bold));
                columnHeaderStyle.Setters.Add(new Setter(PaddingProperty, new Thickness(10, 8, 10, 8)));
                columnHeaderStyle.Setters.Add(new Setter(HorizontalContentAlignmentProperty, HorizontalAlignment.Center));
                dataGrid.ColumnHeaderStyle = columnHeaderStyle;

                // Добавляем столбцы с русскими названиями
                dataGrid.Columns.Add(new DataGridTextColumn
                {
                    Header = "Номер комнаты",
                    Binding = new System.Windows.Data.Binding("[Room_number_str]"),
                    Width = new DataGridLength(1, DataGridLengthUnitType.Star)
                });

                dataGrid.Columns.Add(new DataGridTextColumn
                {
                    Header = "Тип номера",
                    Binding = new System.Windows.Data.Binding("[Room_type]"),
                    Width = new DataGridLength(1, DataGridLengthUnitType.Star)
                });

                dataGrid.Columns.Add(new DataGridTextColumn
                {
                    Header = "Дата заезда",
                    Binding = new System.Windows.Data.Binding("[Check_in_date]")
                    {
                        StringFormat = "dd.MM.yyyy"
                    },
                    Width = new DataGridLength(1, DataGridLengthUnitType.Star)
                });

                dataGrid.Columns.Add(new DataGridTextColumn
                {
                    Header = "Дата выезда",
                    Binding = new System.Windows.Data.Binding("[Check_out_date]")
                    {
                        StringFormat = "dd.MM.yyyy"
                    },
                    Width = new DataGridLength(1, DataGridLengthUnitType.Star)
                });

                dataGrid.Columns.Add(new DataGridTextColumn
                {
                    Header = "Сумма",
                    Binding = new System.Windows.Data.Binding("[Order_price_int]")
                    {
                        StringFormat = "{0:N0} ₽"
                    },
                    Width = new DataGridLength(1, DataGridLengthUnitType.Star)
                });

                dataGrid.Columns.Add(new DataGridTextColumn
                {
                    Header = "Статус",
                    Binding = new System.Windows.Data.Binding("[Status]"),
                    Width = new DataGridLength(1, DataGridLengthUnitType.Star)
                });

                dataGrid.Columns.Add(new DataGridTextColumn
                {
                    Header = "Дата создания",
                    Binding = new System.Windows.Data.Binding("[Created_date]")
                    {
                        StringFormat = "dd.MM.yyyy HH:mm"
                    },
                    Width = new DataGridLength(1, DataGridLengthUnitType.Star)
                });

                // Устанавливаем источник данных
                dataGrid.ItemsSource = bookings.DefaultView;

                grid.Children.Add(dataGrid);
            }
            catch (Exception ex)
            {
                grid.Children.Add(new TextBlock
                {
                    Text = $"Ошибка загрузки бронирований: {ex.Message}",
                    Foreground = Brushes.Red,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(20)
                });
            }

            contentContainer.Children.Add(grid);
        }

        private void ShowCalendar()
        {
            currentCalendarMonth = DateTime.Now;
            txtPageTitle.Text = "Календарь занятости номеров";
            contentContainer.Children.Clear();

            Grid mainGrid = new Grid();
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            // 1. Верхняя панель с управлением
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

            ScrollViewer scrollViewer = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Auto
            };

            StackPanel calendarStack = new StackPanel
            {
                Margin = new Thickness(20),
                MinWidth = 900
            };

            // Создаем календарь
            UpdateCalendarContent(calendarStack);

            scrollViewer.Content = calendarStack;
            calendarPanel.Child = scrollViewer;
            Grid.SetRow(calendarPanel, 1);
            mainGrid.Children.Add(calendarPanel);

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

            StackPanel navigationPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center
            };

            // Навигация по месяцам
            Button prevMonthButton = new Button
            {
                Content = "◀ Предыдущий месяц",
                Style = (Style)FindResource("ActionButton"),
                Width = 150,
                Height = 35,
                Background = new SolidColorBrush(Color.FromRgb(102, 126, 234))
            };
            prevMonthButton.Click += (s, e) =>
            {
                currentCalendarMonth = currentCalendarMonth.AddMonths(-1);
                UpdateCalendarDisplay();
            };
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

            Button nextMonthButton = new Button
            {
                Content = "Следующий месяц ▶",
                Style = (Style)FindResource("ActionButton"),
                Width = 150,
                Height = 35,
                Background = new SolidColorBrush(Color.FromRgb(102, 126, 234))
            };
            nextMonthButton.Click += (s, e) =>
            {
                currentCalendarMonth = currentCalendarMonth.AddMonths(1);
                UpdateCalendarDisplay();
            };
            navigationPanel.Children.Add(nextMonthButton);

            panel.Child = navigationPanel;
            return panel;
        }

        private void UpdateCalendarDisplay()
        {
            if (contentContainer.Children[0] is Grid mainGrid && mainGrid.Children.Count > 1)
            {
                if (mainGrid.Children[1] is Border calendarPanel)
                {
                    var scrollViewer = FindVisualChild<ScrollViewer>(calendarPanel);
                    if (scrollViewer?.Content is StackPanel calendarStack)
                    {
                        calendarStack.Children.Clear();
                        UpdateCalendarContent(calendarStack);

                        // Обновляем заголовок месяца
                        if (mainGrid.Children[0] is Border topPanel)
                        {
                            var navPanel = FindVisualChild<StackPanel>(topPanel);
                            if (navPanel != null)
                            {
                                foreach (var child in navPanel.Children)
                                {
                                    if (child is TextBlock monthText && monthText.Name == "currentMonthText")
                                    {
                                        monthText.Text = currentCalendarMonth.ToString("MMMM yyyy");
                                        break;
                                    }
                                }
                            }
                        }
                    }
                }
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

        private void UpdateCalendarContent(StackPanel calendarStack)
        {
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

            calendarStack.Children.Add(headerPanel);

            // Создаем календарную сетку
            Grid calendarGrid = CreateCalendarGrid();
            calendarStack.Children.Add(calendarGrid);
        }

        private Grid CreateCalendarGrid()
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
            List<BookingData> bookings = LoadBookingsForCalendar(firstDayOfMonth, lastDayOfMonth);

            // Получаем дни месяца
            int daysInMonth = DateTime.DaysInMonth(currentCalendarMonth.Year, currentCalendarMonth.Month);

            // Получаем день недели первого дня месяца (1 = Monday, 7 = Sunday)
            int firstDayOfWeek = ((int)firstDayOfMonth.DayOfWeek == 0) ? 7 : (int)firstDayOfMonth.DayOfWeek;

            // Вычисляем количество строк в календаре
            int totalCells = daysInMonth + (firstDayOfWeek - 1);
            int weeks = (int)Math.Ceiling(totalCells / 7.0);

            // Создаем строки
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
                            // Счетчик занятых номеров (без информации о клиентах)
                            TextBlock occupiedCountText = new TextBlock
                            {
                                Text = $"🔒 Занято: {dayBookings.Count}",
                                FontSize = 10,
                                FontWeight = FontWeights.SemiBold,
                                Margin = new Thickness(0, 0, 0, 2),
                                Foreground = Brushes.DarkRed
                            };
                            cellContent.Children.Add(occupiedCountText);

                            // Информация о типах номеров (без имен клиентов)
                            StackPanel roomsPanel = new StackPanel
                            {
                                Margin = new Thickness(0, 1, 0, 0)
                            };

                            var roomTypes = dayBookings
                                .GroupBy(b => b.RoomType)
                                .Select(g => $"🏨 {g.Key}: {g.Count()}")
                                .Take(3);

                            foreach (var roomType in roomTypes)
                            {
                                TextBlock roomText = new TextBlock
                                {
                                    Text = roomType,
                                    FontSize = 9,
                                    FontStyle = FontStyles.Italic,
                                    TextWrapping = TextWrapping.Wrap,
                                    Foreground = Brushes.DarkRed,
                                    Margin = new Thickness(0, 0, 0, 0.5),
                                    MaxWidth = 120
                                };
                                roomsPanel.Children.Add(roomText);
                            }

                            if (roomTypes.Count() > 3)
                            {
                                TextBlock moreText = new TextBlock
                                {
                                    Text = "... и ещё",
                                    FontSize = 8,
                                    FontStyle = FontStyles.Italic,
                                    Foreground = Brushes.Gray
                                };
                                roomsPanel.Children.Add(moreText);
                            }

                            cellContent.Children.Add(roomsPanel);

                            // Собираем информацию для ToolTip (без информации о клиентах)
                            List<string> tooltipInfo = new List<string>
                            {
                                $"📅 Дата: {currentDate:dd.MM.yyyy}",
                                $"📊 Статус: Занят",
                                $"🏨 Занято номеров: {dayBookings.Count}"
                            };

                            // Добавляем информацию о типах номеров
                            var typeGroups = dayBookings
                                .GroupBy(b => b.RoomType)
                                .Select(g => $"{g.Key}: {g.Count()} номеров");

                            tooltipInfo.Add("");
                            tooltipInfo.Add("Типы номеров:");
                            tooltipInfo.AddRange(typeGroups.Take(4));

                            if (typeGroups.Count() > 4)
                            {
                                tooltipInfo.Add($"... и ещё {typeGroups.Count() - 4} типов");
                            }

                            dayCell.ToolTip = string.Join("\n", tooltipInfo);
                        }
                        else
                        {
                            dayCell.ToolTip = $"📅 Дата: {currentDate:dd.MM.yyyy}\n📊 Статус: Свободен\n✅ Доступно для бронирования";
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

        private List<BookingData> LoadBookingsForCalendar(DateTime startDate, DateTime endDate)
        {
            List<BookingData> bookings = new List<BookingData>();

            try
            {
                // ИЗМЕНЕНО: table name from Order to Orders
                string query = @"
                    SELECT 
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
                    )
                    ORDER BY o.Check_in_date, r.Room_number_str";

                NpgsqlParameter[] parameters = new NpgsqlParameter[]
                {
                    new NpgsqlParameter("@startDate", startDate),
                    new NpgsqlParameter("@endDate", endDate)
                };

                DataTable bookingsData = DBConnection.ExecuteQuery(query, parameters);

                foreach (DataRow row in bookingsData.Rows)
                {
                    bookings.Add(new BookingData
                    {
                        GuestName = "", // Не показываем имена клиентов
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

        private class BookingData
        {
            public string GuestName { get; set; }
            public DateTime CheckIn { get; set; }
            public DateTime CheckOut { get; set; }
            public string RoomNumber { get; set; }
            public string RoomType { get; set; }
            public string Status { get; set; }
        }

        private void ShowServices()
        {
            txtPageTitle.Text = "Услуги отеля";
            contentContainer.Children.Clear();

            ScrollViewer scrollViewer = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto
            };

            StackPanel mainPanel = new StackPanel
            {
                Margin = new Thickness(25)
            };

            try
            {
                string query = "SELECT * FROM Service ORDER BY Service_name_str";
                DataTable services = DBConnection.ExecuteQuery(query);

                if (services.Rows.Count > 0)
                {
                    foreach (DataRow row in services.Rows)
                    {
                        Border serviceCard = CreateServiceCard(row);
                        mainPanel.Children.Add(serviceCard);
                    }
                }
                else
                {
                    mainPanel.Children.Add(new TextBlock
                    {
                        Text = "Услуги временно недоступны",
                        FontStyle = FontStyles.Italic,
                        Foreground = Brushes.Gray,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        Margin = new Thickness(0, 50, 0, 50)
                    });
                }
            }
            catch (Exception ex)
            {
                mainPanel.Children.Add(new TextBlock
                {
                    Text = $"Ошибка загрузки услуг: {ex.Message}",
                    Foreground = Brushes.Red,
                    Margin = new Thickness(0, 10, 0, 0)
                });
            }

            scrollViewer.Content = mainPanel;
            contentContainer.Children.Add(scrollViewer);
        }

        private Border CreateServiceCard(DataRow row)
        {
            Border card = new Border
            {
                Style = (Style)FindResource("RoomCard"),
                Margin = new Thickness(0, 0, 0, 15)
            };

            Grid grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            // Информация об услуге
            StackPanel infoPanel = new StackPanel
            {
                VerticalAlignment = VerticalAlignment.Center
            };

            TextBlock serviceName = new TextBlock
            {
                Text = row["Service_name_str"].ToString(),
                FontSize = 16,
                FontWeight = FontWeights.Bold
            };
            infoPanel.Children.Add(serviceName);

            TextBlock servicePrice = new TextBlock
            {
                Text = $"{Convert.ToDecimal(row["Service_price_int"]):N0} ₽",
                FontSize = 14,
                Foreground = new SolidColorBrush(Color.FromRgb(72, 187, 120)),
                Margin = new Thickness(0, 5, 0, 0)
            };
            infoPanel.Children.Add(servicePrice);

            Grid.SetColumn(infoPanel, 0);
            grid.Children.Add(infoPanel);

            card.Child = grid;
            return card;
        }

        private void ShowProfile()
        {
            txtPageTitle.Text = "Мой профиль";
            contentContainer.Children.Clear();

            if (UserSession.CurrentUser?.ClientId == null || UserSession.CurrentUser.ClientId == 0)
            {
                ShowNotAuthorizedMessage();
                return;
            }

            ScrollViewer scrollViewer = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto
            };

            StackPanel mainPanel = new StackPanel
            {
                Margin = new Thickness(25)
            };

            try
            {
                string query = "SELECT * FROM Client WHERE ID_Client_int = @clientId";
                DataTable clientData = DBConnection.ExecuteQuery(query,
                    new NpgsqlParameter("@clientId", UserSession.CurrentUser.ClientId));

                if (clientData.Rows.Count > 0)
                {
                    DataRow row = clientData.Rows[0];

                    Border profileCard = new Border
                    {
                        Style = (Style)FindResource("RoomCard")
                    };

                    StackPanel profilePanel = new StackPanel();

                    // Заголовок
                    TextBlock title = new TextBlock
                    {
                        Text = "Личная информация",
                        FontSize = 18,
                        FontWeight = FontWeights.Bold,
                        Margin = new Thickness(0, 0, 0, 20)
                    };
                    profilePanel.Children.Add(title);

                    // Информация
                    AddProfileRow(profilePanel, "ФИО", row["Client_name_str"].ToString());
                    AddProfileRow(profilePanel, "Телефон", row["Phone_int"].ToString());
                    AddProfileRow(profilePanel, "Email", row["Mail_str"].ToString());
                    AddProfileRow(profilePanel, "Дата регистрации", Convert.ToDateTime(row["Created_date"]).ToString("dd.MM.yyyy"));

                    profileCard.Child = profilePanel;
                    mainPanel.Children.Add(profileCard);

                    // Кнопка редактирования
                    Button editButton = new Button
                    {
                        Content = "✏️ Редактировать профиль",
                        Style = (Style)FindResource("ActionButton"),
                        Margin = new Thickness(0, 20, 0, 0),
                        Width = 200,
                        HorizontalAlignment = HorizontalAlignment.Right
                    };
                    editButton.Click += (s, e) => EditProfile();
                    mainPanel.Children.Add(editButton);
                }
            }
            catch (Exception ex)
            {
                mainPanel.Children.Add(new TextBlock
                {
                    Text = $"Ошибка загрузки профиля: {ex.Message}",
                    Foreground = Brushes.Red
                });
            }

            scrollViewer.Content = mainPanel;
            contentContainer.Children.Add(scrollViewer);
        }

        private void AddProfileRow(StackPanel panel, string label, string value)
        {
            Grid grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(150) });
            grid.ColumnDefinitions.Add(new ColumnDefinition());

            TextBlock labelText = new TextBlock
            {
                Text = label + ":",
                FontWeight = FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(labelText, 0);
            grid.Children.Add(labelText);

            TextBlock valueText = new TextBlock
            {
                Text = value,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(10, 0, 0, 0)
            };
            Grid.SetColumn(valueText, 1);
            grid.Children.Add(valueText);

            panel.Children.Add(grid);
            panel.Children.Add(new Separator { Margin = new Thickness(0, 10, 0, 10) });
        }

        private void EditProfile()
        {
            if (UserSession.CurrentUser?.ClientId != null)
            {
                ClientManagementWindow clientWindow = new ClientManagementWindow(UserSession.CurrentUser.ClientId.Value);
                clientWindow.Owner = this;
                clientWindow.ShowDialog();
                ShowProfile(); // Обновляем профиль после редактирования
            }
        }

        private void ShowNotAuthorizedMessage()
        {
            Border messageCard = new Border
            {
                Style = (Style)FindResource("RoomCard"),
                Margin = new Thickness(25)
            };

            StackPanel panel = new StackPanel();

            TextBlock title = new TextBlock
            {
                Text = "Требуется авторизация",
                FontSize = 18,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 10)
            };
            panel.Children.Add(title);

            TextBlock message = new TextBlock
            {
                Text = "Для доступа к этой функции необходимо войти в систему как зарегистрированный клиент.",
                FontSize = 14,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 20)
            };
            panel.Children.Add(message);

            Button loginButton = new Button
            {
                Content = "Войти в систему",
                Style = (Style)FindResource("ActionButton"),
                Width = 150
            };
            loginButton.Click += (s, e) =>
            {
                UserSession.CurrentUser = null;
                EnhancedLoginWindow loginWindow = new EnhancedLoginWindow();
                loginWindow.Show();
                this.Close();
            };
            panel.Children.Add(loginButton);

            messageCard.Child = panel;
            contentContainer.Children.Clear();
            contentContainer.Children.Add(messageCard);
        }

        #endregion
    }
}