using System.ComponentModel.DataAnnotations;

namespace DbGeneral.Interface.Models;

public class MasterTable
{
    [Key]
    [Display(Name = "ID")]
    public int Id { get; set; }

    [Required(ErrorMessage = "Nama tabel wajib diisi")]
    [StringLength(100, ErrorMessage = "Nama tabel maksimal 100 karakter")]
    [Display(Name = "Nama Tabel")]
    public string TableName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Schema wajib diisi")]
    [StringLength(50, ErrorMessage = "Schema maksimal 50 karakter")]
    [Display(Name = "Schema")]
    public string SchemaName { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Deskripsi maksimal 500 karakter")]
    [Display(Name = "Deskripsi")]
    public string? Description { get; set; }

    [Display(Name = "Aktif")]
    public bool IsActive { get; set; } = true;

    [Display(Name = "Tanggal Dibuat")]
    public DateTime CreatedDate { get; set; } = DateTime.Now;

    [Display(Name = "Tanggal Diupdate")]
    public DateTime? UpdatedDate { get; set; }
}

