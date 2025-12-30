# Panduan Fitur Create Tabel dan Field

## Fitur yang Tersedia

Aplikasi ini memiliki 2 jenis fitur "Create":

### 1. Create Tabel Master Baru
Membuat tabel baru di database melalui aplikasi tanpa perlu akses langsung ke SQL Server.

### 2. Create Field (Kolom) Baru
Menambahkan kolom baru ke tabel yang sudah ada.

---

## Fitur 1: Create Tabel Master Baru

### Lokasi
Menu: **Kelola Tabel** → **Buat Tabel Baru**
URL: `/MasterTables/Create`

### Langkah-langkah

1. **Buka halaman "Buat Tabel Baru"**
   - Klik menu "Kelola Tabel" → "Buat Tabel Baru"
   - Atau akses langsung: `http://localhost:5194/MasterTables/Create`

2. **Isi informasi tabel**
   - **Nama Tabel**: Nama tabel (contoh: ManPower, Machines, Products)
   - **Schema**: Pilih schema dari dropdown atau ketik schema baru
   - **Deskripsi**: Deskripsi tabel (opsional)

3. **Tentukan kolom-kolom**
   - Klik "Tambah Kolom" untuk menambah kolom
   - Untuk setiap kolom, isi:
     - **Nama Kolom**: Nama field (contoh: Name, Code, Price)
     - **Tipe Data**: String, Integer, Boolean, DateTime, Decimal
     - **Max Length**: Hanya untuk String (1-8000)
     - **Wajib**: Centang jika kolom wajib diisi (NOT NULL)

4. **Klik "Buat Tabel"**
   - Aplikasi akan membuat tabel di database
   - Kolom standar otomatis ditambahkan: Id, IsActive, CreatedDate, UpdatedDate

### Contoh

**Membuat tabel ManPower:**
- Nama Tabel: `ManPower`
- Schema: `mdm`
- Kolom:
  - Name (String, MaxLength: 100, Wajib: ✓)
  - Code (String, MaxLength: 50, Wajib: ✗)
  - Description (String, MaxLength: 200, Wajib: ✗)

**Hasil di database:**
```sql
CREATE TABLE [mdm].[ManPower](
    [Id] [int] IDENTITY(1,1) NOT NULL,
    [Name] [nvarchar](100) NOT NULL,
    [Code] [nvarchar](50) NULL,
    [Description] [nvarchar](200) NULL,
    [IsActive] [bit] NOT NULL DEFAULT(1),
    [CreatedDate] [datetime] NOT NULL DEFAULT(GETDATE()),
    [UpdatedDate] [datetime] NULL,
    CONSTRAINT [PK_ManPower] PRIMARY KEY CLUSTERED ([Id] ASC)
)
```

---

## Fitur 2: Create Field (Kolom) Baru

### Lokasi
Menu: **Kelola Tabel** → Daftar Tabel → Klik tombol **"Field"** pada tabel yang diinginkan
URL: `/TableColumns/Create/{schema}/{table}`

### Langkah-langkah

1. **Buka halaman "Daftar Tabel Master"**
   - Klik menu "Kelola Tabel" → "Daftar Tabel Master"
   - Atau akses: `http://localhost:5194/MasterTables/Index`

2. **Pilih tabel yang ingin ditambah field**
   - Klik tombol **"Field"** pada tabel yang diinginkan
   - Atau klik **"Fields"** untuk melihat field yang sudah ada

3. **Isi informasi field**
   - **Nama Kolom**: Nama field baru (contoh: Email, Phone, Address)
   - **Tipe Data**: String, Integer, Boolean, DateTime, Decimal
   - **Max Length**: Hanya untuk String (1-8000)
   - **Wajib**: Centang jika kolom wajib diisi (NOT NULL)
   - **Default Value**: Nilai default (opsional)

4. **Klik "Tambah Field"**
   - Aplikasi akan menambahkan kolom ke tabel yang sudah ada

### Contoh

**Menambahkan field ke tabel ManPower:**
- Nama Kolom: `Email`
- Tipe Data: `String`
- Max Length: `100`
- Wajib: ✓

**Hasil di database:**
```sql
ALTER TABLE [mdm].[ManPower]
ADD [Email] [nvarchar](100) NOT NULL
```

---

## Workflow Lengkap

### Skenario: Membuat Master Data Baru dari Awal

```
1. Create Tabel Master Baru
   └── Buat tabel "ManPower" di schema "mdm"
       └── Tentukan kolom: Name, Code, Description
       
2. Create Field Tambahan (Opsional)
   └── Tambah field "Email" ke tabel ManPower
   └── Tambah field "Phone" ke tabel ManPower
   
3. Create Data di Tabel (Setelah tabel dibuat)
   └── Tambah data ManPower baru
   └── Isi: Name, Code, Description, Email, Phone
```

---

## Tipe Data yang Didukung

| Tipe Data | SQL Type | Keterangan |
|-----------|----------|------------|
| String | nvarchar | Text, bisa set MaxLength |
| Integer | int | Bilangan bulat |
| Boolean | bit | True/False (1/0) |
| DateTime | datetime | Tanggal dan waktu |
| Decimal | decimal(18,2) | Uang/nilai desimal |

---

## Kolom Standar yang Otomatis Ditambahkan

Setiap tabel yang dibuat akan otomatis memiliki kolom:

1. **Id** - Primary Key (int, IDENTITY)
2. **IsActive** - Status aktif (bit, default: 1)
3. **CreatedDate** - Tanggal dibuat (datetime, default: GETDATE())
4. **UpdatedDate** - Tanggal diupdate (datetime, nullable)

---

## Catatan Penting

1. **Schema akan dibuat otomatis** jika belum ada
2. **Permission otomatis diberikan** ke user `usrvelasto`
3. **Tabel MasterTables** digunakan untuk menyimpan metadata tabel
4. **Tidak bisa menghapus kolom** melalui aplikasi (harus manual di SQL Server)
5. **Validasi dilakukan** sebelum membuat tabel/field

---

## Troubleshooting

### Error: "Table already exists"
**Solusi**: Gunakan nama tabel yang berbeda atau hapus tabel yang sudah ada terlebih dahulu.

### Error: "Column already exists"
**Solusi**: Gunakan nama kolom yang berbeda.

### Error: "Permission denied"
**Solusi**: Pastikan user `usrvelasto` memiliki permission CREATE TABLE dan ALTER TABLE.

### Tabel MasterTables belum ada
**Solusi**: Jalankan script `CREATE_MASTER_TABLES.sql` di SQL Server Management Studio.

---

**Dengan fitur ini, user tidak perlu akses langsung ke SQL Server untuk membuat tabel atau menambah field!**

