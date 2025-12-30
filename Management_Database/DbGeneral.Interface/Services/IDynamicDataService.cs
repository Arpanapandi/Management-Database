using DbGeneral.Interface.Models;

namespace DbGeneral.Interface.Services;

public interface IDynamicDataService
{
    Task<List<Dictionary<string, object?>>> GetAllDataAsync(string schemaName, string tableName);
    Task<Dictionary<string, object?>?> GetDataByIdAsync(string schemaName, string tableName, object id);
    Task<bool> CreateDataAsync(string schemaName, string tableName, Dictionary<string, object?> data);
    Task<bool> UpdateDataAsync(string schemaName, string tableName, object id, Dictionary<string, object?> data);
    Task<bool> DeleteDataAsync(string schemaName, string tableName, object id);
    Task<List<TableColumn>> GetEditableColumnsAsync(string schemaName, string tableName);
    Task<string?> GetPrimaryKeyColumnAsync(string schemaName, string tableName);
}

