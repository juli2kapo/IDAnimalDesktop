using IdAnimal.Web.Components;
using IdAnimal.Web.Services;
using Microsoft.AspNetCore.Components.Authorization;
using Bold.Licensing;

var builder = WebApplication.CreateBuilder(args);
// Clave de Syncfusion/Bold Reports: viene de la configuración del servidor
// (variable de entorno Syncfusion__LicenseKey), nunca del código.
var syncfusionKey = builder.Configuration["Syncfusion:LicenseKey"];
if (!string.IsNullOrWhiteSpace(syncfusionKey))
    Syncfusion.Licensing.SyncfusionLicenseProvider.RegisterLicense(syncfusionKey);
// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Add authentication and authorization
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<AuthStateProvider>();
builder.Services.AddScoped<AuthenticationStateProvider>(provider => 
    provider.GetRequiredService<AuthStateProvider>());
builder.Services.AddAuthorization();
// Cliente HTTP propio: la ficha PDF de un animal baja la foto de morro del API.
builder.Services.AddHttpClient<ReportGenerationService>();

// Add HTTP clients
builder.Services.AddHttpClient<AuthService>();
builder.Services.AddHttpClient<ApiClient>();
builder.Services.AddHttpClient<PublicAnimalService>();
builder.Services.AddScoped<QrService>();

// Add application services
builder.Services.AddScoped<EstablishmentService>();
builder.Services.AddScoped<CattleService>();
builder.Services.AddScoped<CustomDataService>();
builder.Services.AddScoped<ClientPortalService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
