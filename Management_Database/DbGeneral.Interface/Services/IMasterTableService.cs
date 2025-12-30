using DbGeneral.Interface.Models;

namespace DbGeneral.Interface.Services;

public interface IMasterTableService
{
    Task<List<MasterTable>> GetAllAsync();
    Task<MasterTable?> GetByIdAsync(int id);
    Task<bool> CreateTableAsync(MasterTable masterTable, List<TableColumn> columns);
    Task<bool> AddColumnToTableAsync(string schemaName, string tableName, TableColumn column);
    Task<bool> DeleteTableAsync(string schemaName, string tableName);
    Task<bool> TableExistsAsync(string schemaName, string tableName);
    Task<List<string>> GetSchemasAsync();
    Task<List<string>> GetTablesAsync(string schemaName);
    Task<List<TableColumn>> GetTableColumnsAsync(string schemaName, string tableName);
    Task<List<TableInfo>> GetAllTablesFromDatabaseAsync();
}

// Model untuk informasi tabel dari database
public class TableInfo
{
    public string SchemaName { get; set; } = string.Empty;
    public string TableName { get; set; } = string.Empty;
    public string FullName => $"{SchemaName}.{TableName}";
    public int? RecordCount { get; set; }
    public DateTime? CreatedDate { get; set; }
}

