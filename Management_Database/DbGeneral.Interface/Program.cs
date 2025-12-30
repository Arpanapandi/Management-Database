using DbGeneral.Interface.Data;
using DbGeneral.Interface.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorPages();

// Configure DbContext dengan SQL Server
builder.Services.AddDbContext<DbGeneralContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DbGeneralConnection"),
        sqlServerOptions => 
        {
            sqlServerOptions.CommandTimeout(120);
            sqlServerOptions.EnableRetryOnFailure(
                maxRetryCount: 3,
                maxRetryDelay: TimeSpan.FromSeconds(30),
                errorNumbersToAdd: null);
        }
    ));

// Register Services dengan Dependency Injection
builder.Services.AddScoped<IMasterTableService, MasterTableService>();
builder.Services.AddScoped<IDynamicDataService, DynamicDataService>();
// Tambahkan service lainnya di sini sesuai kebutuhan
// builder.Services.AddScoped<IYourService, YourService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}
else
{
    app.UseDeveloperExceptionPage();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthorization();

app.MapRazorPages();

app.Run();
