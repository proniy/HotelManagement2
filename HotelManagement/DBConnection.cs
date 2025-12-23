using System;
using System.Data;
using System.Linq;
using Npgsql;

namespace HotelManagement
{
    public class DBConnection
    {
        //private static string connectionString = "Host=localhost;Database=HotelManagement;Username=postgres;Password=12345;Port=5432";
        private static string connectionString = "Host=localhost;Database=HotelManagement;Username=postgres;Password=4152;Port=5433";

        public static NpgsqlConnection GetConnection()
        {
            return new NpgsqlConnection(connectionString);
        }

        public static bool TestConnection()
        {
            try
            {
                using (var connection = GetConnection())
                {
                    connection.Open();
                    Console.WriteLine("✅ Подключение к базе данных успешно!");
                    return true;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Ошибка подключения: {ex.Message}");
                return false;
            }
        }

        public static DataTable ExecuteQuery(string query, params NpgsqlParameter[] parameters)
        {
            DataTable dt = new DataTable();
            try
            {
                Console.WriteLine($"🚀 Выполняем запрос: {query}");

                using (var connection = GetConnection())
                {
                    connection.Open();
                    using (var command = new NpgsqlCommand(query, connection))
                    {
                        if (parameters != null && parameters.Length > 0)
                        {
                            Console.WriteLine($"📝 Параметры: {parameters.Length}");
                            command.Parameters.AddRange(parameters);
                        }

                        using (var adapter = new NpgsqlDataAdapter(command))
                        {
                            adapter.Fill(dt);
                            Console.WriteLine($"📊 Получено строк: {dt.Rows.Count}");

                            // Выводим отладочную информацию о структуре таблицы
                            if (dt.Rows.Count > 0)
                            {
                                Console.WriteLine("📋 Структура таблицы:");
                                foreach (DataColumn column in dt.Columns)
                                {
                                    Console.WriteLine($"   - {column.ColumnName} ({column.DataType})");
                                }

                                Console.WriteLine("📄 Первые 3 строки:");
                                for (int i = 0; i < Math.Min(3, dt.Rows.Count); i++)
                                {
                                    Console.WriteLine($"   Строка {i + 1}:");
                                    foreach (DataColumn column in dt.Columns)
                                    {
                                        Console.WriteLine($"     {column.ColumnName}: {dt.Rows[i][column]}");
                                    }
                                }
                            }
                            else
                            {
                                Console.WriteLine("⚠️ Запрос вернул 0 строк!");
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Ошибка запроса: {ex.Message}");
                Console.WriteLine($"🔍 StackTrace: {ex.StackTrace}");
            }
            return dt;
        }

        public static int ExecuteNonQuery(string query, params NpgsqlParameter[] parameters)
        {
            try
            {
                using (NpgsqlConnection connection = new NpgsqlConnection(connectionString))
                {
                    connection.Open();
                    Console.WriteLine($"ExecuteNonQuery: Открыто соединение для запроса: {query}");

                    using (NpgsqlCommand command = new NpgsqlCommand(query, connection))
                    {
                        if (parameters != null && parameters.Length > 0)
                        {
                            command.Parameters.AddRange(parameters);
                        }

                        Console.WriteLine($"ExecuteNonQuery: Выполнение команды...");
                        int result = command.ExecuteNonQuery();
                        Console.WriteLine($"ExecuteNonQuery: Результат = {result} строк");
                        return result;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"ExecuteNonQuery ОШИБКА: {ex.Message}");
                Console.WriteLine($"Запрос: {query}");
                Console.WriteLine($"Параметры: {string.Join(", ", parameters?.Select(p => $"{p.ParameterName}={p.Value}") ?? new string[0])}");
                throw;
            }
        }

        public static object ExecuteScalar(string query, params NpgsqlParameter[] parameters)
        {
            object result = null;
            try
            {
                Console.WriteLine($"🚀 Выполняем скалярный запрос: {query}");

                using (var connection = GetConnection())
                {
                    connection.Open();
                    using (var command = new NpgsqlCommand(query, connection))
                    {
                        if (parameters != null && parameters.Length > 0)
                        {
                            command.Parameters.AddRange(parameters);
                        }

                        result = command.ExecuteScalar();
                        Console.WriteLine($"📊 Результат: {result}");
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Ошибка скаляра: {ex.Message}");
            }
            return result;
        }
    }
}