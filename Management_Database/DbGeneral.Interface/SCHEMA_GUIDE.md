# Panduan Penggunaan Schema di Aplikasi

## Konsep

Setiap tabel dapat menggunakan schema yang berbeda sesuai kebutuhan. Schema tidak harus sama untuk semua tabel.

Format: `SchemaName.NamaTabel`

Contoh:
- `mdm.Categories` (jika Categories di schema mdm)
- `hr.ManPower` (jika ManPower di schema hr)
- `production.Machines` (jika Machines di schema production)
- `dbo.Products` (jika Products di schema dbo)

## Implementasi di DbContext

### Pattern Dasar

```csharp
modelBuilder.Entity<NamaModel>(entity =>
{
    entity.ToTable("NamaTabel", "NamaSchema"); // Sesuaikan schema dengan kebutuhan
    entity.HasKey(e => e.Id);
    // Property mapping lainnya
});
```

### Contoh Implementasi dengan Schema Berbeda

```csharp
// Categories → mdm.Categories (jika di schema mdm)
modelBuilder.Entity<Category>(entity =>
{
    entity.ToTable("Categories", "mdm");
    entity.HasKey(e => e.Id);
});

// ManPower → hr.ManPower (jika di schema hr)
modelBuilder.Entity<ManPower>(entity =>
{
    entity.ToTable("ManPower", "hr");
    entity.HasKey(e => e.Id);
});

// Machines → production.Machines (jika di schema production)
modelBuilder.Entity<Machine>(entity =>
{
    entity.ToTable("Machines", "production");
    entity.HasKey(e => e.Id);
});

// Products → dbo.Products (jika di schema dbo/default)
modelBuilder.Entity<Product>(entity =>
{
    entity.ToTable("Products", "dbo");
    entity.HasKey(e => e.Id);
});
```

## Langkah Membuat Tabel Baru

### 1. Cek Schema di Database

Jalankan query untuk melihat schema yang tersedia:

```sql
USE [Velasto]
GO

-- Lihat semua schema
SELECT name FROM sys.schemas ORDER BY name

-- Lihat tabel beserta schemanya
SELECT 
    TABLE_SCHEMA,
    TABLE_NAME
FROM INFORMATION_SCHEMA.TABLES
WHERE TABLE_TYPE = 'BASE TABLE'
ORDER BY TABLE_SCHEMA, TABLE_NAME
```

### 2. Tentukan Schema yang Sesuai

Pilih schema yang sesuai dengan kebutuhan tabel:
- **mdm** - untuk master data management
- **hr** - untuk data human resources
- **production** - untuk data production
- **dbo** - untuk data default
- **custom** - schema lain sesuai kebutuhan

### 3. Buat Model di folder `Models/`

```csharp
// Models/Product.cs
using System.ComponentModel.DataAnnotations;

namespace DbGeneral.Interface.Models;

public class Product
{
    [Key]
    public int Id { get; set; }

    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    // Property lainnya
}
```

### 4. Tambahkan DbSet di DbContext

```csharp
public DbSet<Product> Products { get; set; }
```

### 5. Konfigurasi dengan Schema yang Sesuai

```csharp
modelBuilder.Entity<Product>(entity =>
{
    // Gunakan schema yang sesuai dengan kebutuhan
    // Contoh: "mdm", "hr", "production", "dbo", dll
    entity.ToTable("Products", "nama_schema_yang_sesuai");
    entity.HasKey(e => e.Id);
    // Property mapping lainnya
});
```

## Contoh Skenario

### Skenario 1: Semua Tabel di Schema Berbeda

```csharp
// Categories di schema mdm
modelBuilder.Entity<Category>(entity =>
{
    entity.ToTable("Categories", "mdm");
});

// ManPower di schema hr
modelBuilder.Entity<ManPower>(entity =>
{
    entity.ToTable("ManPower", "hr");
});

// Machines di schema production
modelBuilder.Entity<Machine>(entity =>
{
    entity.ToTable("Machines", "production");
});
```

### Skenario 2: Beberapa Tabel di Schema yang Sama

```csharp
// Categories dan Products di schema mdm
modelBuilder.Entity<Category>(entity =>
{
    entity.ToTable("Categories", "mdm");
});

modelBuilder.Entity<Product>(entity =>
{
    entity.ToTable("Products", "mdm");
});

// ManPower dan Employees di schema hr
modelBuilder.Entity<ManPower>(entity =>
{
    entity.ToTable("ManPower", "hr");
});

modelBuilder.Entity<Employee>(entity =>
{
    entity.ToTable("Employees", "hr");
});
```

### Skenario 3: Tabel di Schema Default (dbo)

```csharp
// Jika tabel di schema default (dbo)
modelBuilder.Entity<Category>(entity =>
{
    entity.ToTable("Categories", "dbo");
    // Atau cukup: entity.ToTable("Categories"); // Default akan pakai dbo
});
```

## Checklist

- [ ] Cek schema yang tersedia di database
- [ ] Tentukan schema yang sesuai untuk setiap tabel
- [ ] Model sudah dibuat di folder `Models/`
- [ ] DbSet sudah ditambahkan di `DbGeneralContext`
- [ ] Konfigurasi menggunakan schema yang sesuai: `entity.ToTable("NamaTabel", "NamaSchema")`
- [ ] Schema sudah ada di database Velasto
- [ ] User `usrvelasto` memiliki permission ke schema tersebut
- [ ] Tabel sudah dibuat di database dengan schema yang sesuai

## Verifikasi di Database

```sql
USE [Velasto]
GO

-- Cek semua schema yang ada
SELECT name FROM sys.schemas ORDER BY name

-- Cek tabel beserta schemanya
SELECT 
    TABLE_SCHEMA,
    TABLE_NAME
FROM INFORMATION_SCHEMA.TABLES
WHERE TABLE_TYPE = 'BASE TABLE'
ORDER BY TABLE_SCHEMA, TABLE_NAME

-- Cek permission user ke schema
SELECT 
    p.name AS PrincipalName,
    s.name AS SchemaName,
    dp.permission_name AS Permission
FROM sys.database_permissions dp
INNER JOIN sys.database_principals p ON dp.grantee_principal_id = p.principal_id
INNER JOIN sys.schemas s ON dp.major_id = s.schema_id
WHERE p.name = 'usrvelasto'
    AND dp.class_desc = 'SCHEMA'
```

## Catatan Penting

1. **Setiap tabel bisa menggunakan schema yang berbeda** sesuai kebutuhan
2. **Format**: `entity.ToTable("NamaTabel", "NamaSchema")`
3. **Tidak perlu validasi tambahan** - EF Core akan error otomatis jika schema/tabel tidak ada
4. **Error handling otomatis** - Jika schema salah, aplikasi akan error dengan pesan jelas
5. **Fleksibel** - Sesuaikan schema dengan kebutuhan bisnis dan organisasi data

## Troubleshooting

### Error: "Invalid object name 'schema.NamaTabel'"

**Penyebab**: Schema atau tabel tidak ada di database

**Solusi**:
1. Pastikan schema sudah dibuat di database
2. Pastikan tabel sudah dibuat di schema yang benar
3. Pastikan user `usrvelasto` memiliki permission ke schema tersebut

### Error: "Cannot find the object 'schema.NamaTabel'"

**Penyebab**: Permission tidak cukup

**Solusi**:
```sql
GRANT SELECT, INSERT, UPDATE, DELETE ON SCHEMA::[nama_schema] TO [usrvelasto]
```

---

**Panduan ini memastikan fleksibilitas penggunaan schema sesuai kebutuhan setiap tabel.**

