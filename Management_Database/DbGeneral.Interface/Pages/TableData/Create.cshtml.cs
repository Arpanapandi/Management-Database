using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using DbGeneral.Interface.Services;
using DbGeneral.Interface.Models;

namespace DbGeneral.Interface.Pages.TableData;

public class CreateModel : PageModel
{
    private readonly IDynamicDataService _dataService;

    public CreateModel(IDynamicDataService dataService)
    {
        _dataService = dataService;
    }

    [BindProperty(SupportsGet = true, Name = "schema")]
    public string SchemaName { get; set; } = string.Empty;

    [BindProperty(SupportsGet = true, Name = "table")]
    public string TableName { get; set; } = string.Empty;

    [BindProperty]
    public Dictionary<string, string> FormData { get; set; } = new();

    public List<TableColumn> Columns { get; set; } = new();

    public async Task OnGetAsync()
    {
        try
        {
            // Validasi SchemaName dan TableName
            if (string.IsNullOrWhiteSpace(SchemaName) || string.IsNullOrWhiteSpace(TableName))
            {
                TempData["ErrorMessage"] = "Schema atau Table name tidak valid.";
                Columns = new List<TableColumn>();
                return;
            }

            Columns = await _dataService.GetEditableColumnsAsync(SchemaName, TableName);
            
            if (Columns == null || !Columns.Any())
            {
                TempData["ErrorMessage"] = "Tidak ada kolom yang dapat diisi untuk tabel ini.";
            }
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = $"Error memuat kolom: {ex.Message}";
            Columns = new List<TableColumn>();
        }
    }

    public async Task<IActionResult> OnPostAsync()
    {
        try
        {
            // Validasi SchemaName dan TableName
            if (string.IsNullOrWhiteSpace(SchemaName) || string.IsNullOrWhiteSpace(TableName))
            {
                TempData["ErrorMessage"] = "Schema atau Table name tidak valid.";
                Columns = await _dataService.GetEditableColumnsAsync(SchemaName, TableName);
                return Page();
            }

            // Reload columns untuk memastikan data terbaru
            Columns = await _dataService.GetEditableColumnsAsync(SchemaName, TableName);
            
            if (Columns == null || !Columns.Any())
            {
                TempData["ErrorMessage"] = "Tidak ada kolom yang dapat diisi untuk tabel ini.";
                return Page();
            }

            var data = new Dictionary<string, object?>();
            
            foreach (var kvp in FormData)
            {
                if (string.IsNullOrWhiteSpace(kvp.Key))
                    continue;
                    
                var column = Columns.FirstOrDefault(c => c.ColumnName.Equals(kvp.Key, StringComparison.OrdinalIgnoreCase));
                if (column != null)
                {
                    object? value = ConvertValue(kvp.Value, column.DataType);
                    
                    // Skip null values untuk kolom yang tidak required
                    if (value == null && column.IsRequired)
                    {
                        TempData["ErrorMessage"] = $"Kolom '{column.ColumnName}' wajib diisi.";
                        return Page();
                    }
                    
                    data[kvp.Key] = value;
                }
            }

            // Pastikan minimal ada data yang akan diinsert
            if (data.Count == 0)
            {
                TempData["ErrorMessage"] = "Tidak ada data yang akan disimpan.";
                return Page();
            }

            var result = await _dataService.CreateDataAsync(SchemaName, TableName, data);

            if (result)
            {
                TempData["SuccessMessage"] = "Data berhasil ditambahkan.";
                return RedirectToPage("./Index", new { schema = SchemaName, table = TableName });
            }
            else
            {
                TempData["ErrorMessage"] = "Gagal menambahkan data. Silakan cek log aplikasi untuk detail error.";
                return Page();
            }
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = $"Error: {ex.Message}";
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

