using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using DbGeneral.Interface.Services;
using DbGeneral.Interface.Models;

namespace DbGeneral.Interface.Pages.TableData;

public class EditModel : PageModel
{
    private readonly IDynamicDataService _dataService;

    public EditModel(IDynamicDataService dataService)
    {
        _dataService = dataService;
    }

    [BindProperty(SupportsGet = true, Name = "schema")]
    public string SchemaName { get; set; } = string.Empty;

    [BindProperty(SupportsGet = true, Name = "table")]
    public string TableName { get; set; } = string.Empty;

    [BindProperty(SupportsGet = true)]
    public string Id { get; set; } = string.Empty;

    [BindProperty]
    public Dictionary<string, string> FormData { get; set; } = new();

    public Dictionary<string, object?>? Data { get; set; }
    public List<TableColumn> Columns { get; set; } = new();
    public string? PrimaryKeyColumn { get; set; }

    public async Task OnGetAsync()
    {
        PrimaryKeyColumn = await _dataService.GetPrimaryKeyColumnAsync(SchemaName, TableName);
        
        // Convert Id string to appropriate type
        object idValue = Id;
        if (PrimaryKeyColumn != null && !string.IsNullOrEmpty(Id))
        {
            // Try to parse as int first, if fails use as string
            if (int.TryParse(Id, out var intId))
            {
                idValue = intId;
            }
        }
        
        Data = await _dataService.GetDataByIdAsync(SchemaName, TableName, idValue);
        Columns = await _dataService.GetEditableColumnsAsync(SchemaName, TableName);

        if (Data != null)
        {
            foreach (var column in Columns)
            {
                if (Data.ContainsKey(column.ColumnName))
                {
                    var value = Data[column.ColumnName];
                    if (value != null)
                    {
                        var dataTypeLower = column.DataType.ToLower();
                        if ((dataTypeLower == "datetime" || dataTypeLower == "smalldatetime" || dataTypeLower == "datetime2") && value is DateTime dt)
                        {
                            FormData[column.ColumnName] = dt.ToString("yyyy-MM-ddTHH:mm");
                        }
                        else if (dataTypeLower == "date" && value is DateTime dateValue)
                        {
                            FormData[column.ColumnName] = dateValue.ToString("yyyy-MM-dd");
                        }
                        else if (dataTypeLower == "time" && value is TimeSpan timeValue)
                        {
                            FormData[column.ColumnName] = timeValue.ToString(@"hh\:mm\:ss");
                        }
                        else if (dataTypeLower == "bool" || dataTypeLower == "bit")
                        {
                            FormData[column.ColumnName] = value.ToString() == "True" || value.ToString() == "1" ? "true" : "false";
                        }
                        else if (dataTypeLower == "uniqueidentifier" || dataTypeLower == "guid")
                        {
                            FormData[column.ColumnName] = value.ToString() ?? "";
                        }
                        else
                        {
                            FormData[column.ColumnName] = value.ToString() ?? "";
                        }
                    }
                }
            }
        }
    }

    public async Task<IActionResult> OnPostAsync()
    {
        try
        {
            var data = new Dictionary<string, object?>();
            
            foreach (var kvp in FormData)
            {
                var column = Columns.FirstOrDefault(c => c.ColumnName == kvp.Key);
                if (column != null)
                {
                    object? value = ConvertValue(kvp.Value, column.DataType);
                    data[kvp.Key] = value;
                }
            }

            // Convert Id to appropriate type
            object idValue = Id;
            if (PrimaryKeyColumn != null && !string.IsNullOrEmpty(Id))
            {
                if (int.TryParse(Id, out var intId))
                {
                    idValue = intId;
                }
            }

            var result = await _dataService.UpdateDataAsync(SchemaName, TableName, idValue, data);

            if (result)
            {
                TempData["SuccessMessage"] = "Data berhasil diupdate.";
                return RedirectToPage("./Index", new { schema = SchemaName, table = TableName });
            }
            else
            {
                TempData["ErrorMessage"] = "Gagal mengupdate data.";
                PrimaryKeyColumn = await _dataService.GetPrimaryKeyColumnAsync(SchemaName, TableName);
                // Reuse idValue yang sudah dideklarasikan di atas
                Data = await _dataService.GetDataByIdAsync(SchemaName, TableName, idValue);
                Columns = await _dataService.GetEditableColumnsAsync(SchemaName, TableName);
                return Page();
            }
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = $"Error: {ex.Message}";
            PrimaryKeyColumn = await _dataService.GetPrimaryKeyColumnAsync(SchemaName, TableName);
            // Convert Id again for error handling
            object errorIdValue = Id;
            if (PrimaryKeyColumn != null && !string.IsNullOrEmpty(Id))
            {
                if (int.TryParse(Id, out var intId))
                {
                    errorIdValue = intId;
                }
            }
            Data = await _dataService.GetDataByIdAsync(SchemaName, TableName, errorIdValue);
            Columns = await _dataService.GetEditableColumnsAsync(SchemaName, TableName);
            return Page();
        }
    }

    private object? ConvertValue(string? value, string dataType)
    {
        if (string.IsNullOrEmpty(value))
            return null;

        return dataType.ToLower() switch
        {
            "int" or "integer" => int.TryParse(value, out var i) ? i : null,
            "bigint" => long.TryParse(value, out var l) ? l : null,
            "smallint" => short.TryParse(value, out var s) ? s : null,
            "tinyint" => byte.TryParse(value, out var b) ? b : null,
            "bool" or "boolean" or "bit" => value == "true" || value == "1",
            "datetime" or "smalldatetime" or "datetime2" => DateTime.TryParse(value, out var dt) ? dt : null,
            "date" => DateTime.TryParse(value, out var d) ? d.Date : null,
            "time" => TimeSpan.TryParse(value, out var t) ? t : null,
            "decimal" or "money" or "smallmoney" or "numeric" => decimal.TryParse(value, out var dec) ? dec : null,
            "float" or "real" => float.TryParse(value, out var f) ? f : null,
            "uniqueidentifier" or "guid" => Guid.TryParse(value, out var g) ? g : null,
            _ => value
        };
    }
}

