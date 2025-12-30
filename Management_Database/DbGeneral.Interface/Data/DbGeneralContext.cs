using Microsoft.EntityFrameworkCore;
using DbGeneral.Interface.Models;

namespace DbGeneral.Interface.Data;

public class DbGeneralContext : DbContext
{
    public DbGeneralContext(DbContextOptions<DbGeneralContext> options)
        : base(options)
    {
    }

    // DbSet untuk semua master data
    public DbSet<MasterTable> MasterTables { get; set; }
    // Tambahkan DbSet lainnya sesuai kebutuhan
    // public DbSet<YourMaster> YourMasters { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // ============================================
        // KONFIGURASI MANPOWER
        // Format: entity.ToTable("NamaTabel", "NamaSchema")
        // Sesuaikan schema dengan kebutuhan tabel
        // ============================================
        // Uncomment setelah model ManPower dibuat
        // modelBuilder.Entity<ManPower>(entity =>
        // {
        //     // Ganti "nama_schema" dengan schema yang sesuai untuk tabel ManPower
        //     // Contoh: "mdm", "hr", "master", "dbo", dll
        //     entity.ToTable("ManPower", "nama_schema"); // Sesuaikan dengan schema di database
        //     entity.HasKey(e => e.Id);
        //     // Property mapping lainnya sesuai struktur tabel
        // });

        // ============================================
        // KONFIGURASI MACHINES
        // Format: entity.ToTable("NamaTabel", "NamaSchema")
        // Sesuaikan schema dengan kebutuhan tabel
        // ============================================
        // Uncomment setelah model Machine dibuat
        // modelBuilder.Entity<Machine>(entity =>
        // {
        //     // Ganti "nama_schema" dengan schema yang sesuai untuk tabel Machines
        //     // Contoh: "mdm", "production", "master", "dbo", dll
        //     entity.ToTable("Machines", "nama_schema"); // Sesuaikan dengan schema di database
        //     entity.HasKey(e => e.Id);
        //     // Property mapping lainnya sesuai struktur tabel
        // });

        // ============================================
        // KONFIGURASI MASTER TABLE (Metadata Tabel)
        // ============================================
        modelBuilder.Entity<MasterTable>(entity =>
        {
            entity.ToTable("MasterTables", "dbo"); // Tabel untuk menyimpan metadata tabel master
            entity.HasKey(e => e.Id);
            entity.Property(e => e.TableName).IsRequired().HasMaxLength(100);
            entity.Property(e => e.SchemaName).IsRequired().HasMaxLength(50);
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.CreatedDate).HasDefaultValueSql("GETDATE()");
        });

        // ============================================
        // UNTUK TABEL BARU:
        // 1. Cek schema yang sesuai di database
        // 2. Gunakan: entity.ToTable("NamaTabel", "NamaSchema")
        // 3. Setiap tabel bisa menggunakan schema yang berbeda
        // ============================================

        // Tambahkan konfigurasi entity lainnya di sini
    }
}

