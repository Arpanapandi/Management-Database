using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using DbGeneral.Interface.Services;
using DbGeneral.Interface.Models;

namespace DbGeneral.Interface.Pages.TableColumns;

public class IndexModel : PageModel
{
    private readonly IMasterTableService _masterTableService;

    public IndexModel(IMasterTableService masterTableService)
    {
        _masterTableService = masterTableService;
    }

    [BindProperty(SupportsGet = true)]
    public string SchemaName { get; set; } = string.Empty;

    [BindProperty(SupportsGet = true)]
    public string TableName { get; set; } = string.Empty;

    public List<TableColumn> Columns { get; set; } = new();

    public async Task OnGetAsync()
    {
        try
        {
            Columns = await _masterTableService.GetTableColumnsAsync(SchemaName, TableName);
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = $"Error memuat field: {ex.Message}";
            Columns = new List<TableColumn>();
        }
    }
}

