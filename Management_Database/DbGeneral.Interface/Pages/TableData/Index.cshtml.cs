using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using DbGeneral.Interface.Services;
using DbGeneral.Interface.Models;

namespace DbGeneral.Interface.Pages.TableData;

public class IndexModel : PageModel
{
    private readonly IDynamicDataService _dataService;

    public IndexModel(IDynamicDataService dataService)
    {
        _dataService = dataService;
    }

    [BindProperty(SupportsGet = true, Name = "schema")]
    public string SchemaName { get; set; } = string.Empty;

    [BindProperty(SupportsGet = true, Name = "table")]
    public string TableName { get; set; } = string.Empty;

    public List<Dictionary<string, object?>> Data { get; set; } = new();
    public List<TableColumn> Columns { get; set; } = new();
    public string? PrimaryKeyColumn { get; set; }

    public async Task OnGetAsync()
    {
        try
        {
            // Validasi SchemaName dan TableName
            if (string.IsNullOrWhiteSpace(SchemaName) || string.IsNullOrWhiteSpace(TableName))
            {
                TempData["ErrorMessage"] = "Schema atau Table name tidak valid.";
                Data = new List<Dictionary<string, object?>>();
                Columns = new List<TableColumn>();
                return;
            }

            PrimaryKeyColumn = await _dataService.GetPrimaryKeyColumnAsync(SchemaName, TableName);
            Data = await _dataService.GetAllDataAsync(SchemaName, TableName);
            Columns = await _dataService.GetEditableColumnsAsync(SchemaName, TableName);
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = $"Error memuat data: {ex.Message}";
            Data = new List<Dictionary<string, object?>>();
            Columns = new List<TableColumn>();
        }
    }
}

