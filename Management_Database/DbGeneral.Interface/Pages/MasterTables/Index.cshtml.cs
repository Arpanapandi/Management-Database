using Microsoft.AspNetCore.Mvc.RazorPages;
using DbGeneral.Interface.Services;
using DbGeneral.Interface.Models;

namespace DbGeneral.Interface.Pages.MasterTables;

public class IndexModel : PageModel
{
    private readonly IMasterTableService _masterTableService;

    public IndexModel(IMasterTableService masterTableService)
    {
        _masterTableService = masterTableService;
    }

    public List<TableInfo> AllTables { get; set; } = new();

    public async Task OnGetAsync()
    {
        try
        {
            // Get all tables from database (including existing ones)
            AllTables = await _masterTableService.GetAllTablesFromDatabaseAsync();
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = $"Error memuat data: {ex.Message}";
            AllTables = new List<TableInfo>();
        }
    }
}

