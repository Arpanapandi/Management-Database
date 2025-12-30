using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using DbGeneral.Interface.Services;

namespace DbGeneral.Interface.Pages.TableData;

public class DeleteModel : PageModel
{
    private readonly IDynamicDataService _dataService;

    public DeleteModel(IDynamicDataService dataService)
    {
        _dataService = dataService;
    }

    [BindProperty(SupportsGet = true, Name = "schema")]
    public string SchemaName { get; set; } = string.Empty;

    [BindProperty(SupportsGet = true, Name = "table")]
    public string TableName { get; set; } = string.Empty;

    [BindProperty(SupportsGet = true)]
    public string Id { get; set; } = string.Empty;

    public Dictionary<string, object?>? Data { get; set; }
    public string? PrimaryKeyColumn { get; set; }

    public async Task OnGetAsync()
    {
        PrimaryKeyColumn = await _dataService.GetPrimaryKeyColumnAsync(SchemaName, TableName);
        
        // Convert Id string to appropriate type
        object idValue = Id;
        if (PrimaryKeyColumn != null && !string.IsNullOrEmpty(Id))
        {
            if (int.TryParse(Id, out var intId))
            {
                idValue = intId;
            }
        }
        
        Data = await _dataService.GetDataByIdAsync(SchemaName, TableName, idValue);
    }

    public async Task<IActionResult> OnPostAsync()
    {
        try
        {
            PrimaryKeyColumn = await _dataService.GetPrimaryKeyColumnAsync(SchemaName, TableName);
            
            // Convert Id to appropriate type
            object idValue = Id;
            if (PrimaryKeyColumn != null && !string.IsNullOrEmpty(Id))
            {
                if (int.TryParse(Id, out var intId))
                {
                    idValue = intId;
                }
            }
            
            var result = await _dataService.DeleteDataAsync(SchemaName, TableName, idValue);

            if (result)
            {
                TempData["SuccessMessage"] = "Data berhasil dihapus.";
                return RedirectToPage("./Index", new { schema = SchemaName, table = TableName });
            }
            else
            {
                TempData["ErrorMessage"] = "Gagal menghapus data.";
                return RedirectToPage("./Index", new { schema = SchemaName, table = TableName });
            }
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = $"Error: {ex.Message}";
            return RedirectToPage("./Index", new { schema = SchemaName, table = TableName });
        }
    }
}

