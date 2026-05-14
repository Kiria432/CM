using Microsoft.Extensions.Configuration;
using Npgsql;

namespace Consent_Manager.Infrastructure
{
    /// <summary>
    /// Управление подключением к базе данных PostgreSQL.
    /// Реализует синглтон-доступ к одному открытому соединению (потокобезопасно).
    /// Также предоставляет метод для создания нового отдельного подключения.
    /// </summary>
    public class DBconn : IDisposable
    {
        private static NpgsqlConnection? _npgsqlConnection;
        private static readonly object _lockObject = new object();
        private bool _disposed = false;

        // Загрузка конфигурации из appsettings.json и переменных окружения
        private static readonly IConfiguration _configuration = new ConfigurationBuilder()
            .AddJsonFile("appsettings.json", optional: true, reloadOnChange: true)
            .AddEnvironmentVariables()
            .Build();

        /// <summary>
        /// Строка подключения, получаемая из конфигурации.
        /// Если в конфигурации нет, используется резервная строка (явно прописанная).
        /// </summary>
        private static string ConnectionString => _configuration.GetConnectionString("DefaultConnection")
            ?? "Server=176.56.14.200;Port=5432;Database=user1;UID=prb01;PWD=prb01;";

        /// <summary>
        /// Статическое свойство, возвращающее одно открытое соединение на всё приложение.
        /// Потокобезопасно за счёт двойной проверки блокировки.
        /// </summary>
        public static NpgsqlConnection SqlConnection
        {
            get
            {
                if (_npgsqlConnection == null || _npgsqlConnection.State != System.Data.ConnectionState.Open)
                {
                    lock (_lockObject)
                    {
                        if (_npgsqlConnection == null || _npgsqlConnection.State != System.Data.ConnectionState.Open)
                        {
                            _npgsqlConnection?.Dispose();
                            _npgsqlConnection = new NpgsqlConnection(ConnectionString);
                            _npgsqlConnection.Open();
                        }
                    }
                }
                return _npgsqlConnection;
            }
        }

        /// <summary>
        /// Создаёт и открывает НОВОЕ подключение к БД.
        /// Рекомендуется использовать этот метод (а не статическое свойство) для избежания проблем с многопоточностью.
        /// </summary>
        public static NpgsqlConnection CreateConnection()
        {
            var connection = new NpgsqlConnection(ConnectionString);
            connection.Open();
            return connection;
        }

        /// <summary>
        /// Асинхронно проверяет возможность подключения к БД, выполняя SELECT 1.
        /// </summary>
        /// <returns>true, если подключение успешно, иначе false</returns>
        public static async Task<bool> TestConnectionAsync()
        {
            try
            {
                using var testConnection = CreateConnection();
                using var command = new NpgsqlCommand("SELECT 1", testConnection);
                await command.ExecuteScalarAsync();
                return true;
            }
            catch
            {
                return false;
            }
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
                _npgsqlConnection?.Close();
                _npgsqlConnection?.Dispose();
                _npgsqlConnection = null;
            }
            _disposed = true;
        }

        ~DBconn()
        {
            Dispose(false);
        }
    }
}