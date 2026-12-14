using AgriConnect.Shared.Json;
using AgriConnect.WebClient.Infrastructure;
using AgriConnect.WebClient.Services;
using Microsoft.AspNetCore.Authentication.Cookies;

// Client application: an ASP.NET Core MVC web app that consumes the AgriConnect
// microservices exclusively through the API Gateway.
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews(o => o.Filters.Add<ApiErrorFilter>())
    .AddJsonOptions(o => AgriJson.Configure(o.JsonSerializerOptions));
builder.Services.AddHttpContextAccessor();
builder.Services.AddTransient<BearerTokenHandler>();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/Account/Login";
        o.AccessDeniedPath = "/Account/AccessDenied";
        o.Cookie.Name = "AgriConnect.Auth";
        o.Cookie.HttpOnly = true;
        o.Cookie.SameSite = SameSiteMode.Lax;
    });

var gatewayUrl = new Uri(builder.Configuration["Gateway:BaseUrl"] ?? "http://localhost:5000/");
void AddGatewayClient<TClient>() where TClient : class =>
    builder.Services.AddHttpClient<TClient>(c => c.BaseAddress = gatewayUrl)
        .AddHttpMessageHandler<BearerTokenHandler>();

AddGatewayClient<AuthApi>();
AddGatewayClient<FarmerApi>();
AddGatewayClient<SupplierApi>();
AddGatewayClient<OfficerApi>();
AddGatewayClient<AdminApi>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// One fixed culture so decimal form values ("240.50") bind the same on every machine locale.
app.UseRequestLocalization(o => o.SetDefaultCulture("en-GB").AddSupportedCultures("en-GB").AddSupportedUICultures("en-GB"));
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");
app.Run();
