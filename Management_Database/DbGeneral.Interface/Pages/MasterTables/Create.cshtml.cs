using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using DbGeneral.Interface.Models;
using DbGeneral.Interface.Services;
using Microsoft.Data.SqlClient;

namespace DbGeneral.Interface.Pages.MasterTables;

public class CreateModel : PageModel
{
    private readonly IMasterTableService _masterTableService;
    private readonly ILogger<CreateModel> _logger;

    public CreateModel(IMasterTableService masterTableService, ILogger<CreateModel> logger)
    {
        _masterTableService = masterTableService;
        _logger = logger;
    }

    [BindProperty]
    public MasterTable MasterTable { get; set; } = new();

    [BindProperty]
    public List<TableColumn> Columns { get; set; } = new();

    public List<SelectListItem> Schemas { get; set; } = new();

    public async Task OnGetAsync()
    {
        try
        {
            var schemas = await _masterTableService.GetSchemasAsync();
            Schemas = schemas.Select(s => new SelectListItem { Text = s, Value = s }).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading schemas");
            Schemas = new List<SelectListItem> { new SelectListItem { Text = "dbo", Value = "dbo" } };
        }
    }

    public async Task<IActionResult> OnPostAsync()
    {
        try
        {
            // Validasi
            if (!ModelState.IsValid)
            {
                var schemas = await _masterTableService.GetSchemasAsync();
                Schemas = schemas.Select(s => new SelectListItem { Text = s, Value = s }).ToList();
                return Page();
            }

            // Cek apakah tabel sudah ada
            var exists = await _masterTableService.TableExistsAsync(MasterTable.SchemaName, MasterTable.TableName);
            if (exists)
            {
                TempData["ErrorMessage"] = $"Tabel '{MasterTable.SchemaName}.{MasterTable.TableName}' sudah ada di database.";
                var schemas = await _masterTableService.GetSchemasAsync();
                Schemas = schemas.Select(s => new SelectListItem { Text = s, Value = s }).ToList();
                return Page();
            }

            // Filter kolom yang valid
            var validColumns = Columns.Where(c => !string.IsNullOrWhiteSpace(c.ColumnName)).ToList();

            if (!validColumns.Any())
            {
                TempData["ErrorMessage"] = "Minimal harus ada 1 kolom selain kolom standar (Id, IsActive, CreatedDate, UpdatedDate).";
                var schemas = await _masterTableService.GetSchemasAsync();
                Schemas = schemas.Select(s => new SelectListItem { Text = s, Value = s }).ToList();
                return Page();
            }

            // Buat tabel
            var result = await _masterTableService.CreateTableAsync(MasterTable, validColumns);

            if (result)
            {
                TempData["SuccessMessage"] = $"Tabel '{MasterTable.SchemaName}.{MasterTable.TableName}' berhasil dibuat dengan {validColumns.Count} kolom.";
                return RedirectToPage("./Index");
            }
            else
            {
                TempData["ErrorMessage"] = "Gagal membuat tabel. Silakan coba lagi atau periksa log aplikasi.";
                var schemas = await _masterTableService.GetSchemasAsync();
                Schemas = schemas.Select(s => new SelectListItem { Text = s, Value = s }).ToList();
                return Page();
            }
        }
        catch (SqlException sqlEx)
        {
            _logger.LogError(sqlEx, "SQL Error creating table. Error Number: {Number}", sqlEx.Number);
            
            string errorMessage = "Error membuat tabel: ";
            if (sqlEx.Number == 2714) // Table already exists
            {
                errorMessage += "Tabel sudah ada di database.";
            }
            else if (sqlEx.Number == 208) // Invalid object name
            {
                errorMessage += "Schema atau object tidak valid.";
            }
            else
            {
                errorMessage += sqlEx.Message;
            }
            
            TempData["ErrorMessage"] = errorMessage;
            var schemas = await _masterTableService.GetSchemasAsync();
            Schemas = schemas.Select(s => new SelectListItem { Text = s, Value = s }).ToList();
            return Page();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error creating table: {Message}", ex.Message);
            TempData["ErrorMessage"] = $"Error: {ex.Message}";
            var schemas = await _masterTableService.GetSchemasAsync();
            Schemas = schemas.Select(s => new SelectListItem { Text = s, Value = s }).ToList();
            return Page();
        }
    }
}

