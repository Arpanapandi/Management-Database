# Db.General Interface

Aplikasi ASP.NET Core 8 Razor Pages untuk mengelola master data database **DB.General** tanpa perlu mengakses SQL Server secara langsung.

## 🎯 Tujuan

Aplikasi ini memungkinkan user melakukan semua operasi data (CRUD) melalui interface web, sehingga tidak perlu mengakses SQL Server secara langsung. Semua perubahan data dilakukan melalui aplikasi ASP.NET dan terintegrasi langsung dengan database.

## 🏗️ Arsitektur

```
User (Browser) 
    ↓
ASP.NET Core Razor Pages (UI Layer)
    ↓
Services (Business Logic Layer)
    ↓
DbContext (Data Access Layer)
    ↓
SQL Server Database (DB.General @ 10.14.149.34)
```

## 📋 Teknologi

- **ASP.NET Core 8** - Framework utama
- **Razor Pages** - UI Framework
- **Entity Framework Core 8** - ORM untuk akses database
- **SQL Server** - Database server
- **Bootstrap 5** - UI Framework
- **Bootstrap Icons** - Icon library

## 📁 Struktur Project

```
DbGeneral.Interface/
├── Data/
│   └── DbGeneralContext.cs          # DbContext untuk EF Core
├── Models/
│   ├── MasterTable.cs              # Model untuk metadata tabel
│   └── TableColumn.cs              # Model untuk kolom tabel
├── Services/
│   ├── IMasterTableService.cs      # Interface untuk manage tabel
│   ├── MasterTableService.cs       # Service untuk create/delete tabel
│   ├── IDynamicDataService.cs      # Interface untuk CRUD data dinamis
│   └── DynamicDataService.cs       # Service untuk CRUD data semua tabel
├── Pages/
│   ├── MasterTables/                # Razor Pages untuk kelola tabel
│   │   ├── Index.cshtml            # Daftar semua tabel
│   │   ├── Create.cshtml           # Form buat tabel baru
│   │   └── Delete.cshtml           # Konfirmasi hapus tabel
│   ├── TableData/                   # Razor Pages untuk CRUD data dinamis
│   │   ├── Index.cshtml            # List data tabel
│   │   ├── Create.cshtml           # Form tambah data
│   │   ├── Edit.cshtml             # Form edit data
│   │   └── Delete.cshtml           # Konfirmasi hapus data
│   ├── TableColumns/                # Razor Pages untuk kelola kolom
│   │   ├── Index.cshtml            # Daftar kolom tabel
│   │   └── Create.cshtml           # Form tambah kolom
│   ├── Shared/
│   │   ├── _Layout.cshtml          # Layout utama
│   │   └── _ValidationScriptsPartial.cshtml
│   ├── _ViewImports.cshtml
│   ├── _ViewStart.cshtml
│   └── Index.cshtml                # Home page
├── wwwroot/
│   ├── css/
│   │   └── site.css                # Custom CSS
│   └── js/
│       └── site.js                 # Custom JavaScript
├── appsettings.json                # Konfigurasi (connection string)
├── Program.cs                      # Entry point aplikasi
└── DbGeneral.Interface.csproj      # Project file
```

## ⚙️ Konfigurasi

### 1. Connection String

Edit file `appsettings.json` dan sesuaikan connection string:

```json
{
  "ConnectionStrings": {
    "DbGeneralConnection": "Server=10.14.149.34;Database=DB.General;User Id=sa;Password=YourPassword;TrustServerCertificate=true;MultipleActiveResultSets=true;Connection Timeout=120;"
  }
}
```

**Opsi Connection String:**

**SQL Server Authentication:**
```
Server=10.14.149.34;Database=DB.General;User Id=sa;Password=YourPassword;TrustServerCertificate=true;MultipleActiveResultSets=true;
```

**Windows Authentication:**
```
Server=10.14.149.34;Database=DB.General;Trusted_Connection=true;TrustServerCertificate=true;MultipleActiveResultSets=true;
```

### 2. Database

Pastikan:
- Database **DB.General** sudah ada di server SQL Server (10.14.149.34)
- User memiliki akses read/write ke database
- Firewall mengizinkan koneksi ke port SQL Server (default: 1433)

## 🚀 Menjalankan Aplikasi

### Development

```bash
cd DbGeneral.Interface
dotnet restore
dotnet run
```

Aplikasi akan berjalan di: `https://localhost:7086` atau `http://localhost:5194`

### Production

```bash
dotnet publish -c Release -o ./publish
cd publish
dotnet DbGeneral.Interface.dll
```

## 📝 Menambah Master Data Baru

Untuk menambah master data baru, gunakan fitur Generic CRUD melalui menu "Kelola Tabel" → "Daftar Tabel Master":

1. **Buat Model** di folder `Models/`
   ```csharp
   public class YourMaster
   {
       [Key]
       public int Id { get; set; }
       // ... properties lainnya
   }
   ```

2. **Tambahkan DbSet** di `DbGeneralContext.cs`
   ```csharp
   public DbSet<YourMaster> YourMasters { get; set; }
   ```

3. **Buat Service Interface** di `Services/IYourMasterService.cs`

4. **Implementasi Service** di `Services/YourMasterService.cs`

5. **Register Service** di `Program.cs`
   ```csharp
   builder.Services.AddScoped<IYourMasterService, YourMasterService>();
   ```

6. **Buat Razor Pages** di `Pages/YourMasters/` (Index, Create, Edit, Delete)

7. **Tambahkan Menu** di `Pages/Shared/_Layout.cshtml`

## 🔑 Fitur

- ✅ CRUD lengkap untuk master data
- ✅ Validasi input di client dan server
- ✅ Error handling yang baik
- ✅ User-friendly interface dengan Bootstrap 5
- ✅ Responsive design
- ✅ Tidak menggunakan foreign key constraints (sesuai requirement)
- ✅ Dependency Injection untuk semua service
- ✅ Logging untuk tracking operasi

## 🔒 Keamanan

- Semua operasi database dilakukan melalui aplikasi
- User tidak perlu akses langsung ke SQL Server
- Validasi data sebelum disimpan ke database
- Error handling untuk mencegah data corruption

## 📌 Catatan Penting

1. **Tidak ada Foreign Key**: Sesuai requirement, aplikasi tidak menggunakan foreign key constraints
2. **Database Existing**: Aplikasi menggunakan database yang sudah ada, bukan membuat database baru
3. **Scalable**: Struktur project dirancang untuk mudah dikembangkan dengan master data baru
4. **Connection Timeout**: Dikonfigurasi 120 detik untuk koneksi yang lambat

## 🛠️ Troubleshooting

### Koneksi ke Database Gagal

1. Pastikan server SQL Server (10.14.149.34) dapat diakses dari komputer Anda
2. Periksa firewall dan pastikan port SQL Server terbuka
3. Verifikasi username dan password di connection string
4. Pastikan database DB.General sudah ada

### Tabel Tidak Ditemukan

1. Pastikan nama tabel di `OnModelCreating` sesuai dengan nama tabel di database
2. Jika tabel belum ada, buat terlebih dahulu di SQL Server atau gunakan EF Core Migrations

### Build Error

1. Pastikan semua NuGet packages terinstall: `dotnet restore`
2. Pastikan menggunakan .NET 8 SDK
3. Periksa error message dan perbaiki sesuai kebutuhan

## 📞 Support

Untuk pertanyaan atau masalah, silakan hubungi tim development.

---

**Dibuat dengan ❤️ menggunakan ASP.NET Core 8**

