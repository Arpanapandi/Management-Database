using System.ComponentModel.DataAnnotations;

namespace DbGeneral.Interface.Models;

public class TableColumn
{
    [Required(ErrorMessage = "Nama kolom wajib diisi")]
    [StringLength(100, ErrorMessage = "Nama kolom maksimal 100 karakter")]
    [Display(Name = "Nama Kolom")]
    public string ColumnName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tipe data wajib diisi")]
    [Display(Name = "Tipe Data")]
    public string DataType { get; set; } = "string"; // string, int, bool, datetime, decimal

    [Display(Name = "Max Length")]
    [Range(1, 8000, ErrorMessage = "Max length harus antara 1-8000")]
    public int? MaxLength { get; set; }

    [Display(Name = "Wajib (NOT NULL)")]
    public bool IsRequired { get; set; } = false;

    [Display(Name = "Default Value")]
    [StringLength(100)]
    public string? DefaultValue { get; set; }

    [Display(Name = "Primary Key")]
    public bool IsPrimaryKey { get; set; } = false;
}

