using Microsoft.EntityFrameworkCore;
using DbGeneral.Interface.Data;
using DbGeneral.Interface.Models;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace DbGeneral.Interface.Services;

public class MasterTableService : IMasterTableService
{
    private readonly DbGeneralContext _context;
    private readonly ILogger<MasterTableService> _logger;
    private readonly IConfiguration _configuration;

    public MasterTableService(
        DbGeneralContext context, 
        ILogger<MasterTableService> logger,
        IConfiguration configuration)
    {
        _context = context;
        _logger = logger;
        _configuration = configuration;
    }

    private string GetConnectionString()
    {
        return _configuration.GetConnectionString("DbGeneralConnection")!;
    }

    public async Task<List<MasterTable>> GetAllAsync()
    {
        try
        {
            return await _context.MasterTables
                .OrderBy(m => m.SchemaName)
                .ThenBy(m => m.TableName)
                .ToListAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting all master tables");
            throw;
        }
    }

    public async Task<MasterTable?> GetByIdAsync(int id)
    {
        try
        {
            return await _context.MasterTables.FindAsync(id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting master table by id: {Id}", id);
            throw;
        }
    }

    public async Task<bool> CreateTableAsync(MasterTable masterTable, List<TableColumn> columns)
    {
        try
        {
            using var connection = new SqlConnection(GetConnectionString());
            await connection.OpenAsync();

            // Buat schema jika belum ada
            var createSchemaSql = $@"
                IF NOT EXISTS (SELECT * FROM sys.schemas WHERE name = '{masterTable.SchemaName}')
                BEGIN
                    EXEC('CREATE SCHEMA [{masterTable.SchemaName}]')
                END";

            using var schemaCommand = new SqlCommand(createSchemaSql, connection);
            await schemaCommand.ExecuteNonQueryAsync();

            // Cek apakah tabel sudah ada
            var checkTableSql = $@"
                SELECT COUNT(*) 
                FROM INFORMATION_SCHEMA.TABLES 
                WHERE TABLE_SCHEMA = '{masterTable.SchemaName}' 
                AND TABLE_NAME = '{masterTable.TableName}'";

            using var checkCommand = new SqlCommand(checkTableSql, connection);
            var result = await checkCommand.ExecuteScalarAsync();
            var exists = result != null && Convert.ToInt32(result) > 0;

            if (exists)
            {
                _logger.LogWarning("Table already exists: {Schema}.{Table}", masterTable.SchemaName, masterTable.TableName);
                return false;
            }

            // Buat tabel dengan kolom-kolom
            var columnsSql = new List<string>();
            
            // Kolom Id (Primary Key) - selalu ada
            columnsSql.Add($"[Id] [int] IDENTITY(1,1) NOT NULL");
            
            // Kolom-kolom yang ditentukan user
            foreach (var column in columns)
            {
                var sqlType = GetSqlType(column.DataType, column.MaxLength);
                var nullable = column.IsRequired ? "NOT NULL" : "NULL";
                var defaultValue = !string.IsNullOrEmpty(column.DefaultValue) 
                    ? $"DEFAULT {GetDefaultValue(column.DataType, column.DefaultValue)}" 
                    : "";
                
                var columnDef = $"[{column.ColumnName}] {sqlType} {nullable}";
                if (!string.IsNullOrEmpty(defaultValue))
                {
                    columnDef += $" {defaultValue}";
                }
                
                columnsSql.Add(columnDef);
            }

            // Kolom standar dihapus - user bebas membuat kolom sendiri sesuai kebutuhan
            // Jika user ingin IsActive, CreatedDate, atau UpdatedDate, mereka bisa menambahkannya secara manual

            var createTableSql = $@"
                CREATE TABLE [{masterTable.SchemaName}].[{masterTable.TableName}](
                    {string.Join(",\n                    ", columnsSql)},
                    CONSTRAINT [PK_{masterTable.TableName}] PRIMARY KEY CLUSTERED ([Id] ASC)
                )";

            using var tableCommand = new SqlCommand(createTableSql, connection);
            await tableCommand.ExecuteNonQueryAsync();

            // Berikan permission ke user
            try
            {
                var grantSql = $@"
                    GRANT SELECT, INSERT, UPDATE, DELETE ON SCHEMA::[{masterTable.SchemaName}] TO [usrvelasto]";

                using var grantCommand = new SqlCommand(grantSql, connection);
                await grantCommand.ExecuteNonQueryAsync();
            }
            catch (SqlException grantEx)
            {
                // Log warning tapi lanjutkan, karena permission mungkin sudah ada
                _logger.LogWarning(grantEx, "Warning granting permission for {Schema}.{Table}. Table created but permission may not be granted.", 
                    masterTable.SchemaName, masterTable.TableName);
            }

            // Simpan metadata ke tabel MasterTables (opsional, tidak critical)
            try
            {
                masterTable.CreatedDate = DateTime.Now;
                _context.MasterTables.Add(masterTable);
                await _context.SaveChangesAsync();
                _logger.LogInformation("Metadata saved to MasterTables: {Schema}.{Table}", masterTable.SchemaName, masterTable.TableName);
            }
            catch (Exception metadataEx)
            {
                // Log warning tapi tetap return true karena tabel sudah berhasil dibuat
                _logger.LogWarning(metadataEx, "Warning: Table {Schema}.{Table} created successfully but metadata could not be saved to MasterTables. This is not critical.", 
                    masterTable.SchemaName, masterTable.TableName);
            }

            _logger.LogInformation("Table created successfully: {Schema}.{Table}", masterTable.SchemaName, masterTable.TableName);
            return true;
        }
        catch (SqlException sqlEx)
        {
            _logger.LogError(sqlEx, "SQL Error creating table: {Schema}.{Table}. Error Number: {Number}", 
                masterTable.SchemaName, masterTable.TableName, sqlEx.Number);
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating table: {Schema}.{Table}", masterTable.SchemaName, masterTable.TableName);
            return false;
        }
    }

    public async Task<bool> AddColumnToTableAsync(string schemaName, string tableName, TableColumn column)
    {
        try
        {
            using var connection = new SqlConnection(GetConnectionString());
            await connection.OpenAsync();

            // Cek apakah kolom sudah ada
            var checkColumnSql = $@"
                SELECT COUNT(*) 
                FROM INFORMATION_SCHEMA.COLUMNS 
                WHERE TABLE_SCHEMA = '{schemaName}' 
                AND TABLE_NAME = '{tableName}' 
                AND COLUMN_NAME = '{column.ColumnName}'";

            using var checkCommand = new SqlCommand(checkColumnSql, connection);
            var result = await checkCommand.ExecuteScalarAsync();
            var exists = result != null && Convert.ToInt32(result) > 0;

            if (exists)
            {
                _logger.LogWarning("Column already exists: {Schema}.{Table}.{Column}", schemaName, tableName, column.ColumnName);
                return false;
            }

            // Validasi input
            if (string.IsNullOrWhiteSpace(column.ColumnName))
            {
                _logger.LogError("Column name is empty");
                throw new ArgumentException("Nama kolom tidak boleh kosong");
            }

            if (string.IsNullOrWhiteSpace(column.DataType))
            {
                _logger.LogError("Data type is empty for column: {Column}", column.ColumnName);
                throw new ArgumentException("Tipe data tidak boleh kosong");
            }

            // Cek apakah tabel sudah ada data
            var checkDataSql = $"SELECT COUNT(*) FROM [{schemaName}].[{tableName}]";
            using var checkDataCommand = new SqlCommand(checkDataSql, connection);
            var dataCount = await checkDataCommand.ExecuteScalarAsync();
            var hasData = dataCount != null && Convert.ToInt32(dataCount) > 0;

            var sqlType = GetSqlType(column.DataType, column.MaxLength);
            
            // Jika tabel sudah ada data dan kolom NOT NULL, ubah menjadi NULL
            // User bisa mengisi datanya melalui form edit
            string nullable;
            if (hasData && column.IsRequired)
            {
                nullable = "NULL";
                _logger.LogInformation("Table has data, converting NOT NULL column to NULL: {Schema}.{Table}.{Column}", 
                    schemaName, tableName, column.ColumnName);
            }
            else
            {
                nullable = column.IsRequired ? "NOT NULL" : "NULL";
            }
            
            // Build ALTER TABLE statement - pastikan tidak ada spasi ekstra
            var alterTableSql = $"ALTER TABLE [{schemaName}].[{tableName}] ADD [{column.ColumnName}] {sqlType} {nullable}";
            
            // Tambahkan DEFAULT value jika user memberikan (hanya untuk kolom yang tidak diubah menjadi NULL)
            if (!string.IsNullOrWhiteSpace(column.DefaultValue) && !(hasData && column.IsRequired))
            {
                var defaultValue = GetDefaultValue(column.DataType, column.DefaultValue);
                alterTableSql += $" DEFAULT {defaultValue}";
            }

            _logger.LogInformation("Executing SQL: {Sql}", alterTableSql);

            using var alterCommand = new SqlCommand(alterTableSql, connection);
            await alterCommand.ExecuteNonQueryAsync();

            _logger.LogInformation("Column added successfully: {Schema}.{Table}.{Column}", schemaName, tableName, column.ColumnName);
            return true;
        }
        catch (SqlException sqlEx)
        {
            _logger.LogError(sqlEx, "SQL Error adding column: {Schema}.{Table}.{Column}. Error Number: {Number}, Message: {Message}", 
                schemaName, tableName, column?.ColumnName ?? "unknown", sqlEx.Number, sqlEx.Message);
            throw; // Re-throw untuk ditangani di controller dengan error message yang lebih spesifik
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error adding column: {Schema}.{Table}.{Column}. Message: {Message}", 
                schemaName, tableName, column?.ColumnName ?? "unknown", ex.Message);
            throw; // Re-throw untuk ditangani di controller
        }
    }

    public async Task<bool> DeleteTableAsync(string schemaName, string tableName)
    {
        try
        {
            // Drop table dari database
            using (var connection = new SqlConnection(GetConnectionString()))
            {
                await connection.OpenAsync();

                var dropTableSql = $@"DROP TABLE [{schemaName}].[{tableName}]";

                using var dropCommand = new SqlCommand(dropTableSql, connection);
                await dropCommand.ExecuteNonQueryAsync();
            }

            // Hapus metadata di MasterTables (jika ada)
            try
            {
                var metas = await _context.MasterTables
                    .Where(m => m.SchemaName == schemaName && m.TableName == tableName)
                    .ToListAsync();

                if (metas.Any())
                {
                    _context.MasterTables.RemoveRange(metas);
                    await _context.SaveChangesAsync();
                    _logger.LogInformation("Metadata removed from MasterTables: {Schema}.{Table}", schemaName, tableName);
                }
            }
            catch (Exception metaEx)
            {
                // Jangan gagalkan delete tabel hanya karena gagal hapus metadata
                _logger.LogWarning(metaEx, "Table {Schema}.{Table} deleted but failed to remove metadata from MasterTables.", schemaName, tableName);
            }

            _logger.LogInformation("Table deleted successfully: {Schema}.{Table}", schemaName, tableName);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting table: {Schema}.{Table}", schemaName, tableName);
            return false;
        }
    }

    public async Task<bool> TableExistsAsync(string schemaName, string tableName)
    {
        try
        {
            using var connection = new SqlConnection(GetConnectionString());
            await connection.OpenAsync();

            var sql = $@"
                SELECT COUNT(*) 
                FROM INFORMATION_SCHEMA.TABLES 
                WHERE TABLE_SCHEMA = '{schemaName}' 
                AND TABLE_NAME = '{tableName}'";

            using var command = new SqlCommand(sql, connection);
            var result = await command.ExecuteScalarAsync();
            return Convert.ToInt32(result) > 0;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking table existence: {Schema}.{Table}", schemaName, tableName);
            return false;
        }
    }

    public async Task<List<string>> GetSchemasAsync()
    {
        try
        {
            using var connection = new SqlConnection(GetConnectionString());
            await connection.OpenAsync();

            var sql = "SELECT name FROM sys.schemas WHERE name NOT IN ('guest', 'INFORMATION_SCHEMA', 'sys') ORDER BY name";
            using var command = new SqlCommand(sql, connection);
            using var reader = await command.ExecuteReaderAsync();

            var schemas = new List<string>();
            while (await reader.ReadAsync())
            {
                schemas.Add(reader.GetString(0));
            }

            return schemas;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting schemas");
            return new List<string> { "dbo" }; // Default schema
        }
    }

    public async Task<List<string>> GetTablesAsync(string schemaName)
    {
        try
        {
            using var connection = new SqlConnection(GetConnectionString());
            await connection.OpenAsync();

            var sql = $@"
                SELECT TABLE_NAME 
                FROM INFORMATION_SCHEMA.TABLES 
                WHERE TABLE_SCHEMA = '{schemaName}' 
                AND TABLE_TYPE = 'BASE TABLE'
                ORDER BY TABLE_NAME";

            using var command = new SqlCommand(sql, connection);
            using var reader = await command.ExecuteReaderAsync();

            var tables = new List<string>();
            while (await reader.ReadAsync())
            {
                tables.Add(reader.GetString(0));
            }

            return tables;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting tables for schema: {Schema}", schemaName);
            return new List<string>();
        }
    }

    public async Task<List<TableColumn>> GetTableColumnsAsync(string schemaName, string tableName)
    {
        try
        {
            using var connection = new SqlConnection(GetConnectionString());
            await connection.OpenAsync();

            var sql = $@"
                SELECT 
                    COLUMN_NAME,
                    DATA_TYPE,
                    CHARACTER_MAXIMUM_LENGTH,
                    IS_NULLABLE,
                    COLUMN_DEFAULT
                FROM INFORMATION_SCHEMA.COLUMNS
                WHERE TABLE_SCHEMA = '{schemaName}' 
                AND TABLE_NAME = '{tableName}'
                ORDER BY ORDINAL_POSITION";

            using var command = new SqlCommand(sql, connection);
            using var reader = await command.ExecuteReaderAsync();

            var columns = new List<TableColumn>();
            while (await reader.ReadAsync())
            {
                var column = new TableColumn
                {
                    ColumnName = reader.GetString(0),
                    DataType = MapDataType(reader.GetString(1)),
                    MaxLength = reader.IsDBNull(2) ? null : reader.GetInt32(2),
                    IsRequired = reader.GetString(3) == "NO",
                    DefaultValue = reader.IsDBNull(4) ? null : reader.GetString(4)
                };
                columns.Add(column);
            }

            return columns;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting columns for table: {Schema}.{Table}", schemaName, tableName);
            return new List<TableColumn>();
        }
    }

    private string GetSqlType(string dataType, int? maxLength)
    {
        return dataType.ToLower() switch
        {
            // Text/String types
            "string" or "nvarchar" => maxLength.HasValue && maxLength > 0 
                ? $"[nvarchar]({maxLength})" 
                : "[nvarchar](MAX)",
            "varchar" => maxLength.HasValue && maxLength > 0 
                ? $"[varchar]({maxLength})" 
                : "[varchar](MAX)",
            "char" => maxLength.HasValue && maxLength > 0 
                ? $"[char]({maxLength})" 
                : "[char](1)",
            "nchar" => maxLength.HasValue && maxLength > 0 
                ? $"[nchar]({maxLength})" 
                : "[nchar](1)",
            "text" => "[text]",
            "ntext" => "[ntext]",
            
            // Integer types
            "int" or "integer" => "[int]",
            "bigint" => "[bigint]",
            "smallint" => "[smallint]",
            "tinyint" => "[tinyint]",
            
            // Decimal/Numeric types
            "decimal" => "[decimal](18,2)",
            "numeric" => "[numeric](18,2)",
            "money" => "[money]",
            "smallmoney" => "[smallmoney]",
            "float" => "[float]",
            "real" => "[real]",
            
            // Date/Time types
            "datetime" => "[datetime]",
            "date" => "[date]",
            "time" => "[time]",
            "smalldatetime" => "[smalldatetime]",
            "datetime2" => "[datetime2]",
            
            // Boolean
            "bool" or "boolean" or "bit" => "[bit]",
            
            // Other types
            "uniqueidentifier" or "guid" => "[uniqueidentifier]",
            "binary" => maxLength.HasValue && maxLength > 0 
                ? $"[binary]({maxLength})" 
                : "[binary](1)",
            "varbinary" => maxLength.HasValue && maxLength > 0 
                ? $"[varbinary]({maxLength})" 
                : "[varbinary](MAX)",
            
            _ => "[nvarchar](100)"
        };
    }

    private string GetDefaultValue(string dataType, string defaultValue)
    {
        return dataType.ToLower() switch
        {
            "string" or "text" or "nvarchar" or "varchar" or "char" or "nchar" or "ntext" => $"'{defaultValue}'",
            "int" or "integer" or "bigint" or "smallint" or "tinyint" => defaultValue,
            "bool" or "boolean" or "bit" => defaultValue == "true" || defaultValue == "1" ? "1" : "0",
            "datetime" or "date" or "time" or "smalldatetime" or "datetime2" => 
                defaultValue.ToUpper() == "GETDATE()" ? "GETDATE()" : $"'{defaultValue}'",
            "decimal" or "money" or "smallmoney" or "numeric" or "float" or "real" => defaultValue,
            "uniqueidentifier" or "guid" => $"'{defaultValue}'",
            "binary" or "varbinary" => defaultValue,
            _ => $"'{defaultValue}'"
        };
    }

    /// <summary>
    /// Mendapatkan default value otomatis berdasarkan tipe data untuk kolom NOT NULL
    /// </summary>
    private string GetAutoDefaultValue(string dataType)
    {
        return dataType.ToLower() switch
        {
            "string" or "text" or "nvarchar" or "varchar" or "char" or "nchar" or "ntext" => "''",
            "int" or "integer" or "bigint" or "smallint" or "tinyint" => "0",
            "bool" or "boolean" or "bit" => "0",
            "datetime" or "smalldatetime" or "datetime2" => "GETDATE()",
            "date" => "CAST(GETDATE() AS DATE)",
            "time" => "CAST(GETDATE() AS TIME)",
            "decimal" or "money" or "smallmoney" or "numeric" => "0",
            "float" or "real" => "0",
            "uniqueidentifier" or "guid" => "NEWID()",
            "binary" or "varbinary" => "0x00",
            _ => "''"
        };
    }

    private string MapDataType(string sqlDataType)
    {
        return sqlDataType.ToLower() switch
        {
            "nvarchar" or "varchar" or "char" or "nchar" or "text" or "ntext" => "string",
            "int" => "int",
            "bigint" => "bigint",
            "smallint" => "smallint",
            "tinyint" => "tinyint",
            "bit" => "bool",
            "datetime" or "smalldatetime" or "datetime2" => "datetime",
            "date" => "date",
            "time" => "time",
            "decimal" or "money" or "smallmoney" or "numeric" => "decimal",
            "float" or "real" => "float",
            "uniqueidentifier" => "uniqueidentifier",
            "binary" or "varbinary" => "binary",
            _ => "string"
        };
    }

    public async Task<List<TableInfo>> GetAllTablesFromDatabaseAsync()
    {
        try
        {
            using var connection = new SqlConnection(GetConnectionString());
            await connection.OpenAsync();

            var sql = @"
                SELECT 
                    t.TABLE_SCHEMA,
                    t.TABLE_NAME
                FROM INFORMATION_SCHEMA.TABLES t
                WHERE t.TABLE_TYPE = 'BASE TABLE'
                AND t.TABLE_SCHEMA NOT IN ('sys', 'INFORMATION_SCHEMA')
                ORDER BY t.TABLE_SCHEMA, t.TABLE_NAME";

            using var command = new SqlCommand(sql, connection);
            using var reader = await command.ExecuteReaderAsync();

            var tables = new List<TableInfo>();
            while (await reader.ReadAsync())
            {
                var schemaName = reader.GetString(0);
                var tableName = reader.GetString(1);
                
                tables.Add(new TableInfo
                {
                    SchemaName = schemaName,
                    TableName = tableName,
                    RecordCount = null // Will be calculated separately if needed
                });
            }

            // Get record counts separately to avoid connection issues
            foreach (var table in tables)
            {
                try
                {
                    using var countConnection = new SqlConnection(GetConnectionString());
                    await countConnection.OpenAsync();
                    var countSql = $"SELECT COUNT(*) FROM [{table.SchemaName}].[{table.TableName}]";
                    using var countCommand = new SqlCommand(countSql, countConnection);
                    var result = await countCommand.ExecuteScalarAsync();
                    table.RecordCount = result != null ? Convert.ToInt32(result) : 0;
                }
                catch
                {
                    table.RecordCount = 0;
                }
            }

            return tables;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting all tables from database");
            return new List<TableInfo>();
        }
    }
}

