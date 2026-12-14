using AgriConnect.Shared.Hosting;
using AgriConnect.SupplierService.Data;
using AgriConnect.SupplierService.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.AddAgriConnectServiceDefaults("Supplier");

builder.Services.AddDbContext<SupplierDbContext>(o =>
    o.UseSqlite(builder.Configuration.GetConnectionString("SupplierDb")));

builder.Services.AddInternalServiceClient<AdminClient, AdminClient>("Admin");
builder.Services.AddInternalServiceClient<FarmerClient, FarmerClient>("Farmer");

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<SupplierDbContext>();
    db.Database.EnsureCreated();
    SupplierSeeder.Seed(db);
}

app.UseAgriConnectServiceDefaults();
app.Run();
