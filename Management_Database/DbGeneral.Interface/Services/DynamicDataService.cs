using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using DbGeneral.Interface.Models;

namespace DbGeneral.Interface.Services;

public class DynamicDataService : IDynamicDataService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<DynamicDataService> _logger;
    private readonly IMasterTableService _masterTableService;

    public DynamicDataService(
        IConfiguration configuration,
        ILogger<DynamicDataService> logger,
        IMasterTableService masterTableService)
    {
        _configuration = configuration;
        _logger = logger;
        _masterTableService = masterTableService;
    }

    private string GetConnectionString()
    {
        return _configuration.GetConnectionString("DbGeneralConnection")!;
    }

    public async Task<List<Dictionary<string, object?>>> GetAllDataAsync(string schemaName, string tableName)
    {
        try
        {
            using var connection = new SqlConnection(GetConnectionString());
            await connection.OpenAsync();

            // Get primary key column untuk ORDER BY
            var primaryKey = await GetPrimaryKeyColumnAsync(schemaName, tableName);
            var orderByClause = primaryKey != null ? $"ORDER BY [{primaryKey}] DESC" : "";

            var sql = $"SELECT * FROM [{schemaName}].[{tableName}] {orderByClause}";
            using var command = new SqlCommand(sql, connection);
            using var reader = await command.ExecuteReaderAsync();

            var results = new List<Dictionary<string, object?>>();
            while (await reader.ReadAsync())
            {
                var row = new Dictionary<string, object?>();
                for (int i = 0; i < reader.FieldCount; i++)
                {
                    var columnName = reader.GetName(i);
                    var value = reader.IsDBNull(i) ? null : reader.GetValue(i);
                    row[columnName] = value;
                }
                results.Add(row);
            }

            return results;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting data from {Schema}.{Table}", schemaName, tableName);
            throw;
        }
    }

    public async Task<Dictionary<string, object?>?> GetDataByIdAsync(string schemaName, string tableName, object id)
    {
        try
        {
            var primaryKey = await GetPrimaryKeyColumnAsync(schemaName, tableName);
            if (primaryKey == null)
            {
                _logger.LogError("Primary key not found for table {Schema}.{Table}", schemaName, tableName);
                return null;
            }

            using var connection = new SqlConnection(GetConnectionString());
            await connection.OpenAsync();

            var sql = $"SELECT * FROM [{schemaName}].[{tableName}] WHERE [{primaryKey}] = @Id";
            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@Id", id);
            
            using var reader = await command.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                var row = new Dictionary<string, object?>();
                for (int i = 0; i < reader.FieldCount; i++)
                {
                    var columnName = reader.GetName(i);
                    var value = reader.IsDBNull(i) ? null : reader.GetValue(i);
                    row[columnName] = value;
                }
                return row;
            }

            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting data by id from {Schema}.{Table}", schemaName, tableName);
            throw;
        }
    }

    public async Task<bool> CreateDataAsync(string schemaName, string tableName, Dictionary<string, object?> data)
    {
        try
        {
            // Validasi input
            if (string.IsNullOrWhiteSpace(schemaName) || string.IsNullOrWhiteSpace(tableName))
            {
                _logger.LogError("SchemaName or TableName is empty");
                return false;
            }

            if (data == null || data.Count == 0)
            {
                _logger.LogError("Data dictionary is empty for {Schema}.{Table}", schemaName, tableName);
                return false;
            }

            // Get primary key dan system columns
            var primaryKey = await GetPrimaryKeyColumnAsync(schemaName, tableName);
            var allColumns = await _masterTableService.GetTableColumnsAsync(schemaName, tableName);
            var columnNames = allColumns.Select(c => c.ColumnName).ToList();

            // Remove primary key dan system columns (jika ada)
            if (primaryKey != null)
            {
                data.Remove(primaryKey);
            }
            data.Remove("Id"); // Fallback jika primary key bukan Id
            // Tidak menghapus CreatedDate, UpdatedDate, atau IsActive - biarkan user yang tentukan
            // Jika kolom ini ada di tabel dan user tidak mengisi, akan NULL atau sesuai default value di database

            // Filter out empty keys dan hanya ambil kolom yang ada di tabel
            var validData = data
                .Where(kvp => !string.IsNullOrWhiteSpace(kvp.Key) && 
                             columnNames.Contains(kvp.Key, StringComparer.OrdinalIgnoreCase))
                .ToDictionary(kvp => kvp.Key, kvp => kvp.Value);
            
            if (validData.Count == 0)
            {
                _logger.LogError("No valid columns to insert for {Schema}.{Table}", schemaName, tableName);
                return false;
            }

            using var connection = new SqlConnection(GetConnectionString());
            await connection.OpenAsync();

            var columns = string.Join(", ", validData.Keys.Select(k => $"[{k}]"));
            var values = string.Join(", ", validData.Keys.Select(k => $"@{k}"));
            
            var sql = $"INSERT INTO [{schemaName}].[{tableName}] ({columns}) VALUES ({values})";
            
            _logger.LogDebug("Executing SQL: {Sql}", sql);
            
            using var command = new SqlCommand(sql, connection);
            foreach (var kvp in validData)
            {
                var paramName = $"@{kvp.Key}";
                var paramValue = kvp.Value ?? DBNull.Value;
                command.Parameters.AddWithValue(paramName, paramValue);
            }

            await command.ExecuteNonQueryAsync();
            _logger.LogInformation("Data created in {Schema}.{Table}", schemaName, tableName);
            return true;
        }
        catch (SqlException sqlEx)
        {
            _logger.LogError(sqlEx, "SQL Error creating data in {Schema}.{Table}. Error Number: {Number}, Message: {Message}", 
                schemaName, tableName, sqlEx.Number, sqlEx.Message);
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating data in {Schema}.{Table}. Message: {Message}", schemaName, tableName, ex.Message);
            return false;
        }
    }

    public async Task<bool> UpdateDataAsync(string schemaName, string tableName, object id, Dictionary<string, object?> data)
    {
        try
        {
            var primaryKey = await GetPrimaryKeyColumnAsync(schemaName, tableName);
            if (primaryKey == null)
            {
                _logger.LogError("Primary key not found for table {Schema}.{Table}", schemaName, tableName);
                return false;
            }

            var allColumns = await _masterTableService.GetTableColumnsAsync(schemaName, tableName);
            var columnNames = allColumns.Select(c => c.ColumnName).ToList();

            // Remove primary key dan system columns
            if (primaryKey != null)
            {
                data.Remove(primaryKey);
            }
            data.Remove("Id"); // Fallback
            // Tidak menghapus CreatedDate atau UpdatedDate - biarkan user yang tentukan
            // Tidak set UpdatedDate otomatis - user bebas mengisi atau tidak

            // Filter hanya kolom yang ada di tabel
            var validData = data
                .Where(kvp => !string.IsNullOrWhiteSpace(kvp.Key) && 
                             columnNames.Contains(kvp.Key, StringComparer.OrdinalIgnoreCase))
                .ToDictionary(kvp => kvp.Key, kvp => kvp.Value);

            if (validData.Count == 0)
            {
                _logger.LogError("No valid columns to update for {Schema}.{Table}", schemaName, tableName);
                return false;
            }

            using var connection = new SqlConnection(GetConnectionString());
            await connection.OpenAsync();

            var setClause = string.Join(", ", validData.Keys.Select(k => $"[{k}] = @{k}"));
            var sql = $"UPDATE [{schemaName}].[{tableName}] SET {setClause} WHERE [{primaryKey}] = @Id";
            
            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@Id", id);
            foreach (var kvp in validData)
            {
                command.Parameters.AddWithValue($"@{kvp.Key}", kvp.Value ?? DBNull.Value);
            }

            await command.ExecuteNonQueryAsync();
            _logger.LogInformation("Data updated in {Schema}.{Table}", schemaName, tableName);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating data in {Schema}.{Table}", schemaName, tableName);
            return false;
        }
    }

    public async Task<bool> DeleteDataAsync(string schemaName, string tableName, object id)
    {
        try
        {
            var primaryKey = await GetPrimaryKeyColumnAsync(schemaName, tableName);
            if (primaryKey == null)
            {
                _logger.LogError("Primary key not found for table {Schema}.{Table}", schemaName, tableName);
                return false;
            }

            using var connection = new SqlConnection(GetConnectionString());
            await connection.OpenAsync();

            var sql = $"DELETE FROM [{schemaName}].[{tableName}] WHERE [{primaryKey}] = @Id";
            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@Id", id);

            await command.ExecuteNonQueryAsync();
            _logger.LogInformation("Data deleted from {Schema}.{Table}", schemaName, tableName);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting data from {Schema}.{Table}", schemaName, tableName);
            return false;
        }
    }

    public async Task<List<TableColumn>> GetEditableColumnsAsync(string schemaName, string tableName)
    {
        try
        {
            var allColumns = await _masterTableService.GetTableColumnsAsync(schemaName, tableName);
            var primaryKey = await GetPrimaryKeyColumnAsync(schemaName, tableName);
            
        // Exclude primary key dan system columns
        return allColumns
            .Where(c => 
                (primaryKey == null || !c.ColumnName.Equals(primaryKey, StringComparison.OrdinalIgnoreCase)) &&
                !c.ColumnName.Equals("Id", StringComparison.OrdinalIgnoreCase) &&
                !c.ColumnName.Equals("CreatedDate", StringComparison.OrdinalIgnoreCase) &&
                !c.ColumnName.Equals("UpdatedDate", StringComparison.OrdinalIgnoreCase) &&
                !c.ColumnName.Equals("IsActive", StringComparison.OrdinalIgnoreCase))
            .ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting editable columns from {Schema}.{Table}", schemaName, tableName);
            return new List<TableColumn>();
        }
    }

    public async Task<string?> GetPrimaryKeyColumnAsync(string schemaName, string tableName)
    {
        try
        {
            using var connection = new SqlConnection(GetConnectionString());
            await connection.OpenAsync();

            var sql = $@"
                SELECT COLUMN_NAME
                FROM INFORMATION_SCHEMA.KEY_COLUMN_USAGE
                WHERE TABLE_SCHEMA = '{schemaName}'
                AND TABLE_NAME = '{tableName}'
                AND CONSTRAINT_NAME IN (
                    SELECT CONSTRAINT_NAME
                    FROM INFORMATION_SCHEMA.TABLE_CONSTRAINTS
                    WHERE TABLE_SCHEMA = '{schemaName}'
                    AND TABLE_NAME = '{tableName}'
                    AND CONSTRAINT_TYPE = 'PRIMARY KEY'
                )";

            using var command = new SqlCommand(sql, connection);
            var result = await command.ExecuteScalarAsync();
            
            if (result != null)
            {
                return result.ToString();
            }

            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting primary key column for {Schema}.{Table}", schemaName, tableName);
            return null;
        }
    }
}

