using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using DbGeneral.Interface.Services;
using DbGeneral.Interface.Models;

namespace DbGeneral.Interface.Pages.MasterTables;

public class DeleteModel : PageModel
{
    private readonly IMasterTableService _masterTableService;
    private readonly ILogger<DeleteModel> _logger;

    public DeleteModel(IMasterTableService masterTableService, ILogger<DeleteModel> logger)
    {
        _masterTableService = masterTableService;
        _logger = logger;
    }

    [BindProperty(SupportsGet = true, Name = "schema")]
    public string SchemaName { get; set; } = string.Empty;

    [BindProperty(SupportsGet = true, Name = "table")]
    public string TableName { get; set; } = string.Empty;

    public TableInfo? TableInfo { get; set; }

    public async Task OnGetAsync()
    {
        try
        {
            var allTables = await _masterTableService.GetAllTablesFromDatabaseAsync();
            TableInfo = allTables.FirstOrDefault(t =>
                t.SchemaName.Equals(SchemaName, StringComparison.OrdinalIgnoreCase) &&
                t.TableName.Equals(TableName, StringComparison.OrdinalIgnoreCase));

            if (TableInfo == null)
            {
                TempData["ErrorMessage"] = $"Tabel '{SchemaName}.{TableName}' tidak ditemukan.";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading table info for delete: {Schema}.{Table}", SchemaName, TableName);
            TempData["ErrorMessage"] = $"Error memuat informasi tabel: {ex.Message}";
        }
    }

    public async Task<IActionResult> OnPostAsync()
    {
        try
        {
            if (string.IsNullOrWhiteSpace(SchemaName) || string.IsNullOrWhiteSpace(TableName))
            {
                TempData["ErrorMessage"] = "Schema atau Table name tidak valid.";
                return RedirectToPage("./Index");
            }

            var result = await _masterTableService.DeleteTableAsync(SchemaName, TableName);

            if (result)
            {
                TempData["SuccessMessage"] = $"Tabel '{SchemaName}.{TableName}' berhasil dihapus.";
            }
            else
            {
                TempData["ErrorMessage"] = $"Gagal menghapus tabel '{SchemaName}.{TableName}'. Lihat log untuk detail.";
            }

            return RedirectToPage("./Index");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting table: {Schema}.{Table}", SchemaName, TableName);
            TempData["ErrorMessage"] = $"Error menghapus tabel: {ex.Message}";
            return RedirectToPage("./Index");
        }
    }
}
