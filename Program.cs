using AgriConnect.FarmerService.Clients;
using AgriConnect.FarmerService.Data;
using AgriConnect.FarmerService.Services;
using AgriConnect.Shared.Hosting;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.AddAgriConnectServiceDefaults("Farmer");

builder.Services.AddDbContext<FarmerDbContext>(o =>
    o.UseSqlite(builder.Configuration.GetConnectionString("FarmerDb")));

builder.Services.AddScoped<SupplyRequestWorkflow>();
builder.Services.AddInternalServiceClient<AdminClient, AdminClient>("Admin");
builder.Services.AddInternalServiceClient<SupplierClient, SupplierClient>("Supplier");
builder.Services.AddInternalServiceClient<OfficerClient, OfficerClient>("Officer");

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<FarmerDbContext>();
    db.Database.EnsureCreated();
    FarmerSeeder.Seed(db);
}

app.UseAgriConnectServiceDefaults();
app.Run();
