using AgriConnect.OfficerService.Data;
using AgriConnect.OfficerService.Services;
using AgriConnect.Shared.Hosting;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.AddAgriConnectServiceDefaults("Officer");

builder.Services.AddDbContext<OfficerDbContext>(o =>
    o.UseSqlite(builder.Configuration.GetConnectionString("OfficerDb")));

builder.Services.AddInternalServiceClient<FarmerClient, FarmerClient>("Farmer");
builder.Services.AddInternalServiceClient<SupplierClient, SupplierClient>("Supplier");

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<OfficerDbContext>();
    db.Database.EnsureCreated();
    OfficerSeeder.Seed(db);
}

app.UseAgriConnectServiceDefaults();
app.Run();
