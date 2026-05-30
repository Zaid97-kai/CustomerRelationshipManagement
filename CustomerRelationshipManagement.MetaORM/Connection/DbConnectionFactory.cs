using CustomerRelationshipManagement.Core.Settings;
using Microsoft.Data.SqlClient;
using System.Data;

namespace CustomerRelationshipManagement.MetaORM.Connection
{
    /// <summary>
    /// Фабрика подключений к базе данных
    /// </summary>
    public class DbConnectionFactory : IDisposable
    {
        private readonly DatabaseSettings _settings;
        private SqlConnection _metadataConnection;
        private SqlConnection _dataConnection;
        private readonly SemaphoreSlim _lock = new(1, 1);

        public DbConnectionFactory(DatabaseSettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        /// <summary>Получить подключение к БД мета-данных</summary>
        public async Task<SqlConnection> GetMetadataConnectionAsync()
        {
            if (_metadataConnection == null)
            {
                await _lock.WaitAsync();
                try
                {
                    if (_metadataConnection == null)
                    {
                        _metadataConnection = CreateConnection(_settings.MetadataConnectionString);
                    }
                }
                finally
                {
                    _lock.Release();
                }
            }

            if (_metadataConnection.State != ConnectionState.Open)
            {
                await _metadataConnection.OpenAsync();
            }

            return _metadataConnection;
        }

        /// <summary>Получить подключение к основной БД данных</summary>
        public async Task<SqlConnection> GetDataConnectionAsync()
        {
            if (_dataConnection == null)
            {
                await _lock.WaitAsync();
                try
                {
                    if (_dataConnection == null)
                    {
                        _dataConnection = CreateConnection(_settings.DataConnectionString);
                    }
                }
                finally
                {
                    _lock.Release();
                }
            }

            if (_dataConnection.State != ConnectionState.Open)
            {
                await _dataConnection.OpenAsync();
            }

            return _dataConnection;
        }

        /// <summary>Создать новое подключение (без кеширования)</summary>
        public SqlConnection CreateNewMetadataConnection()
        {
            return CreateConnection(_settings.MetadataConnectionString);
        }

        /// <summary>Создать новое подключение к данным (без кеширования)</summary>
        public SqlConnection CreateNewDataConnection()
        {
            return CreateConnection(_settings.DataConnectionString);
        }

        private SqlConnection CreateConnection(string connectionString)
        {
            return _settings.DatabaseType?.ToLower() switch
            {
                "postgresql" or "postgres" => throw new NotSupportedException("PostgreSQL requires Npgsql package"),
                "sqlite" => throw new NotSupportedException("SQLite requires Microsoft.Data.Sqlite package"),
                _ => new SqlConnection(connectionString)
            };
        }

        /// <summary>Проверить соединение с БД</summary>
        public async Task<bool> TestConnectionAsync()
        {
            try
            {
                await using var connection = CreateNewMetadataConnection();
                await connection.OpenAsync();
                return connection.State == ConnectionState.Open;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>Получить информацию о версии БД</summary>
        public async Task<string> GetDatabaseVersionAsync()
        {
            await using var connection = CreateNewMetadataConnection();
            await connection.OpenAsync();
            return connection.ServerVersion;
        }

        public void Dispose()
        {
            _metadataConnection?.Dispose();
            _dataConnection?.Dispose();
            _lock?.Dispose();
        }
    }
}