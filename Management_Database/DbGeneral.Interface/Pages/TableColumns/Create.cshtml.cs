using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using DbGeneral.Interface.Models;
using DbGeneral.Interface.Services;
using Microsoft.Data.SqlClient;

namespace DbGeneral.Interface.Pages.TableColumns;

public class CreateModel : PageModel
{
    private readonly IMasterTableService _masterTableService;
    private readonly ILogger<CreateModel> _logger;

    public CreateModel(IMasterTableService masterTableService, ILogger<CreateModel> logger)
    {
        _masterTableService = masterTableService;
        _logger = logger;
    }

    [BindProperty(SupportsGet = true, Name = "schema")]
    public string SchemaName { get; set; } = string.Empty;

    [BindProperty(SupportsGet = true, Name = "table")]
    public string TableName { get; set; } = string.Empty;

    [BindProperty]
    public TableColumn Column { get; set; } = new();

    public Task OnGetAsync()
    {
        // Page loaded, ready for input
        return Task.CompletedTask;
    }

    public async Task<IActionResult> OnPostAsync()
    {
        try
        {
            // Validasi SchemaName dan TableName
            if (string.IsNullOrWhiteSpace(SchemaName))
            {
                ModelState.AddModelError("SchemaName", "Schema wajib diisi");
            }
            
            if (string.IsNullOrWhiteSpace(TableName))
            {
                ModelState.AddModelError("TableName", "Nama tabel wajib diisi");
            }

            // Validasi Column
            if (string.IsNullOrWhiteSpace(Column?.ColumnName))
            {
                ModelState.AddModelError("Column.ColumnName", "Nama kolom wajib diisi");
            }

            if (!ModelState.IsValid)
            {
                return Page();
            }

            // Cek apakah tabel ada
            var tableExists = await _masterTableService.TableExistsAsync(SchemaName, TableName);
            if (!tableExists)
            {
                TempData["ErrorMessage"] = $"Tabel '{SchemaName}.{TableName}' tidak ditemukan.";
                return Page();
            }

            // Cek apakah kolom sudah ada
            var existingColumns = await _masterTableService.GetTableColumnsAsync(SchemaName, TableName);
            if (Column != null && existingColumns.Any(c => c.ColumnName.Equals(Column.ColumnName, StringComparison.OrdinalIgnoreCase)))
            {
                TempData["ErrorMessage"] = $"Kolom '{Column.ColumnName}' sudah ada di tabel '{SchemaName}.{TableName}'.";
                return Page();
            }

            // Validasi Column tidak null
            if (Column == null)
            {
                TempData["ErrorMessage"] = "Data kolom tidak valid.";
                return Page();
            }

            // Tambah kolom
            try
            {
                var result = await _masterTableService.AddColumnToTableAsync(SchemaName, TableName, Column);

                if (result)
                {
                    TempData["SuccessMessage"] = $"Field '{Column.ColumnName}' berhasil ditambahkan ke tabel '{SchemaName}.{TableName}'.";
                    return RedirectToPage("/MasterTables/Index");
                }
                else
                {
                    TempData["ErrorMessage"] = "Gagal menambahkan field. Silakan coba lagi atau periksa log aplikasi.";
                    return Page();
                }
            }
            catch (SqlException sqlEx)
            {
                // Error sudah di-log di service, sekarang tampilkan ke user
                throw; // Akan ditangani di catch block di bawah
            }
        }
        catch (SqlException sqlEx)
        {
            _logger.LogError(sqlEx, "SQL Error adding column. Error Number: {Number}, Message: {Message}", sqlEx.Number, sqlEx.Message);
            
            string errorMessage = "Error menambahkan field: ";
            if (sqlEx.Number == 2705) // Column already exists
            {
                errorMessage += "Kolom sudah ada di tabel.";
            }
            else if (sqlEx.Number == 4922) // ALTER TABLE only allows adding columns that can contain nulls
            {
                errorMessage += "Tidak dapat menambahkan kolom NOT NULL tanpa DEFAULT value jika tabel sudah memiliki data. Sistem akan otomatis menambahkan default value.";
            }
            else if (sqlEx.Number == 156) // Incorrect syntax
            {
                errorMessage += "Syntax SQL tidak valid. Pastikan tipe data dan parameter benar.";
            }
            else if (sqlEx.Number == 207) // Invalid column name
            {
                errorMessage += "Nama kolom tidak valid. Pastikan tidak menggunakan karakter khusus.";
            }
            else
            {
                errorMessage += $"{sqlEx.Message} (Error Number: {sqlEx.Number})";
            }
            
            TempData["ErrorMessage"] = errorMessage;
            return Page();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error adding column: {Message}", ex.Message);
            TempData["ErrorMessage"] = $"Error: {ex.Message}";
            return Page();
        }
    }
}

