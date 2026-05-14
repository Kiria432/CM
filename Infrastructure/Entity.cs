using System.Collections.Concurrent;
using System.Reflection;
using System.Windows;
using Npgsql;

namespace Consent_Manager.Infrastructure
{
    /// <summary>
    /// Универсальный слой доступа к данным (DAL).
    /// Выполняет SQL-запросы и маппит результаты в объекты заданного типа T.
    /// </summary>
    public class Entity : IDisposable
    {
        // Кэш свойств для каждого типа T (ускоряет рефлексию)
        private static readonly ConcurrentDictionary<Type, PropertyInfo[]> _propertyCache = new();
        private bool _disposed = false;

        /// <summary>
        /// Асинхронно выполняет SELECT и возвращает список объектов типа T.
        /// Маппинг происходит по ПОРЯДКУ колонок в SELECT (важно: порядок свойств в T должен совпадать с порядком колонок).
        /// </summary>
        /// <typeparam name="T">Тип объекта, свойства которого соответствуют колонкам результата</typeparam>
        /// <param name="sqlString">SQL-запрос (SELECT)</param>
        /// <param name="parameters">Параметры запроса (NpgsqlParameter)</param>
        /// <returns>Список заполненных объектов</returns>
        public static async Task<List<T>> ExecuteAsync<T>(string sqlString, params NpgsqlParameter[] parameters) where T : new()
        {
            var list = new List<T>();
            var properties = GetCachedProperties<T>();

            try
            {
                using var connection = DBconn.CreateConnection();
                using var command = new NpgsqlCommand(sqlString, connection);
                command.Parameters.AddRange(parameters);

                using var reader = await command.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    var element = new T();

                    // Маппинг по индексу колонки (порядок должен совпадать с порядком свойств в T)
                    for (int i = 0; i < Math.Min(properties.Length, reader.FieldCount); i++)
                    {
                        var value = reader.IsDBNull(i) ? null : reader.GetValue(i);

                        if (value != null)
                        {
                            var prop = properties[i];
                            var targetType = prop.PropertyType;

                            // Определяем, является ли тип свойства Nullable<T>
                            var underlyingType = Nullable.GetUnderlyingType(targetType);
                            bool isNullable = underlyingType != null;
                            var actualType = underlyingType ?? targetType;

                            try
                            {
                                // Конвертация DateOnly -> DateTime (PostgreSQL date -> DateTime)
                                if (actualType == typeof(DateTime) && value is DateOnly dateOnly)
                                {
                                    var dateTimeValue = dateOnly.ToDateTime(TimeOnly.MinValue);
                                    prop.SetValue(element, isNullable ? dateTimeValue : (object)dateTimeValue);
                                }
                                // Если значение уже DateTime
                                else if (actualType == typeof(DateTime) && value is DateTime dateTime)
                                {
                                    prop.SetValue(element, isNullable ? dateTime : (object)dateTime);
                                }
                                // Конвертация bigint (long) -> int (например, для COUNT(*))
                                else if (actualType == typeof(int) && value is long longValue)
                                {
                                    prop.SetValue(element, isNullable ? (int)longValue : (object)(int)longValue);
                                }
                                // Для строк всегда ToString()
                                else if (actualType == typeof(string))
                                {
                                    prop.SetValue(element, value.ToString());
                                }
                                else
                                {
                                    prop.SetValue(element, Convert.ChangeType(value, actualType));
                                }
                            }
                            catch (Exception ex)
                            {
                                System.Diagnostics.Debug.WriteLine($"Property: {prop.Name}, Value: {value} ({value.GetType()}), Target: {actualType}, Error: {ex.Message}");
                                throw;
                            }
                        }
                    }

                    list.Add(element);
                }
            }
            catch (Exception ex)
            {
                HandleException(ex);
            }

            return list;
        }

        /// <summary>
        /// Синхронная версия ExecuteAsync (блокирует поток).
        /// Не рекомендуется для использования в UI, оставлена для обратной совместимости.
        /// </summary>
        public static List<T> Execute<T>(string sqlString, params NpgsqlParameter[] parameters) where T : new()
        {
            return ExecuteAsync<T>(sqlString, parameters).GetAwaiter().GetResult();
        }

        /// <summary>
        /// Асинхронно возвращает одно числовое значение (например, COUNT, SUM).
        /// </summary>
        /// <returns>Число (long), или 0 при ошибке/отсутствии данных</returns>
        public static async Task<long> NumExecuteAsync(string sqlString, params NpgsqlParameter[] parameters)
        {
            try
            {
                using var connection = DBconn.CreateConnection();
                using var command = new NpgsqlCommand(sqlString, connection);
                command.Parameters.AddRange(parameters);

                var result = await command.ExecuteScalarAsync();

                if (result == null || result == DBNull.Value)
                    return 0;

                if (result is long longResult)
                    return longResult;
                if (result is int intResult)
                    return intResult;

                return Convert.ToInt64(result);
            }
            catch (Exception ex)
            {
                HandleException(ex);
                return 0;
            }
        }

        public static long NumExecute(string sqlString, params NpgsqlParameter[] parameters)
        {
            return NumExecuteAsync(sqlString, parameters).GetAwaiter().GetResult();
        }

        /// <summary>
        /// Асинхронно возвращает строковое значение из первой колонки первой строки результата.
        /// </summary>
        public static async Task<string> StringExecuteAsync(string sqlString, params NpgsqlParameter[] parameters)
        {
            try
            {
                using var connection = DBconn.CreateConnection();
                using var command = new NpgsqlCommand(sqlString, connection);
                command.Parameters.AddRange(parameters);

                var result = await command.ExecuteScalarAsync();
                return result?.ToString() ?? string.Empty;
            }
            catch (Exception ex)
            {
                HandleException(ex);
                return string.Empty;
            }
        }

        public static string StringExecute(string sqlString, params NpgsqlParameter[] parameters)
        {
            return StringExecuteAsync(sqlString, parameters).GetAwaiter().GetResult();
        }

        /// <summary>
        /// Асинхронно выполняет INSERT, UPDATE, DELETE и возвращает количество затронутых строк.
        /// </summary>
        /// <returns>Количество строк, или -1 при ошибке</returns>
        public static async Task<int> ExecuteNonQueryAsync(string sqlString, params NpgsqlParameter[] parameters)
        {
            try
            {
                using var connection = DBconn.CreateConnection();
                using var command = new NpgsqlCommand(sqlString, connection);
                command.Parameters.AddRange(parameters);

                return await command.ExecuteNonQueryAsync();
            }
            catch (Exception ex)
            {
                HandleException(ex);
                return -1;
            }
        }

        public static int ExecuteNonQuery(string sqlString, params NpgsqlParameter[] parameters)
        {
            return ExecuteNonQueryAsync(sqlString, parameters).GetAwaiter().GetResult();
        }

        /// <summary>
        /// Возвращает список строк (первая колонка) из произвольного SQL-запроса.
        /// Используется для получения имён таблиц, списка значений и т.п.
        /// </summary>
        public static async Task<List<string>> GetTablesAsync(string sqlCommand, params NpgsqlParameter[] parameters)
        {
            var tablesName = new List<string>();

            try
            {
                using var connection = DBconn.CreateConnection();
                using var command = new NpgsqlCommand(sqlCommand, connection);
                command.Parameters.AddRange(parameters);

                using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    tablesName.Add(reader.GetString(0));
                }
            }
            catch (Exception ex)
            {
                HandleException(ex);
            }

            return tablesName;
        }

        public static List<string> GetTables(string sqlCommand, params NpgsqlParameter[] parameters)
        {
            return GetTablesAsync(sqlCommand, parameters).GetAwaiter().GetResult();
        }

        /// <summary>
        /// Возвращает список кортежей (имя_колонки, тип_данных) для результата запроса.
        /// Используется генератором моделей.
        /// </summary>
        public static async Task<List<Tuple<string, string>>> GetPropertiesAsync(string sqlCommand, params NpgsqlParameter[] parameters)
        {
            var tuples = new List<Tuple<string, string>>();

            try
            {
                using var connection = DBconn.CreateConnection();
                using var command = new NpgsqlCommand(sqlCommand, connection);
                command.Parameters.AddRange(parameters);

                using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    var tableProp = reader.GetString(0);
                    var tableType = reader.GetString(1);
                    tuples.Add(new Tuple<string, string>(tableProp, tableType));
                }
            }
            catch (Exception ex)
            {
                HandleException(ex);
            }

            return tuples;
        }

        public static List<Tuple<string, string>> GetProperties(string sqlCommand, params NpgsqlParameter[] parameters)
        {
            return GetPropertiesAsync(sqlCommand, parameters).GetAwaiter().GetResult();
        }

        /// <summary>
        /// Возвращает результат SQL-запроса в виде DataTable (для удобной привязки к гридам).
        /// </summary>
        public static async Task<System.Data.DataTable> GetDataTableAsync(string sqlString, params NpgsqlParameter[] parameters)
        {
            var dataTable = new System.Data.DataTable();

            try
            {
                using var connection = DBconn.CreateConnection();
                using var command = new NpgsqlCommand(sqlString, connection);
                command.Parameters.AddRange(parameters);

                using var adapter = new NpgsqlDataAdapter(command);
                await Task.Run(() => adapter.Fill(dataTable));
            }
            catch (Exception ex)
            {
                HandleException(ex);
            }

            return dataTable;
        }

        /// <summary>
        /// Возвращает кэшированный массив свойств для типа T.
        /// </summary>
        private static PropertyInfo[] GetCachedProperties<T>()
        {
            return _propertyCache.GetOrAdd(typeof(T), type => type.GetProperties());
        }

        /// <summary>
        /// Обрабатывает исключения, возникающие при работе с БД.
        /// Выводит отладочную информацию и показывает сообщение пользователю (в UI-потоке).
        /// </summary>
        private static void HandleException(Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Database error: {ex}");

            Application.Current?.Dispatcher?.Invoke(() =>
            {
                MessageBox.Show($"Ошибка базы данных: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            });
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (!_disposed && disposing)
            {
                // Здесь можно добавить очистку, если потребуется
            }
            _disposed = true;
        }
    }
}