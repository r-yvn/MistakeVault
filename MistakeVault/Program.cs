using MistakeVault.Components;
using MistakeVault.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// ---- Data layer ------------------------------------------------------------
var url = builder.Configuration["Supabase:Url"];
var key = builder.Configuration["Supabase:Key"];
if (string.IsNullOrWhiteSpace(url) || string.IsNullOrWhiteSpace(key))
    throw new InvalidOperationException("Supabase:Url and Supabase:Key must be configured in appsettings.Development.json, user-secrets, or environment variables.");
var supabase = new Supabase.Client(url, key,
    new Supabase.SupabaseOptions { AutoConnectRealtime = false });
await supabase.InitializeAsync();
builder.Services.AddSingleton(supabase);
builder.Services.AddScoped<IVaultRepository, SupabaseVaultRepository>();
builder.Services.AddScoped<SupabaseStorageService>();

// Per-browser-tab services (one set per Blazor circuit).
builder.Services.AddScoped<AuthState>();
builder.Services.AddScoped<VaultService>();
builder.Services.AddScoped<UiState>();



var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
    app.UseHttpsRedirection();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);

app.UseAntiforgery();
app.UseStaticFiles();
app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
