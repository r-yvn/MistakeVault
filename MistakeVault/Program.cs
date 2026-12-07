using MistakeVault.Components;
using MistakeVault.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// TODO [SUPABASE]: EDIT THIS FILE — Register Supabase.Client (configured from appsettings.json)
// and swap InMemoryVaultRepository for your SupabaseVaultRepository implementation.
// ---- Data layer ------------------------------------------------------------
// Everything the UI needs goes through IVaultRepository. Today it is an
// in-memory store with a seeded demo student. To connect Supabase,
// implement IVaultRepository with Supabase/Npgsql and swap this registration.
var url = builder.Configuration["Supabase:Url"]!;
var key = builder.Configuration["Supabase:Key"]!;
var supabase = new Supabase.Client(url, key,
    new Supabase.SupabaseOptions { AutoConnectRealtime = false });
await supabase.InitializeAsync();
builder.Services.AddSingleton(supabase);
builder.Services.AddSingleton<IVaultRepository, InMemoryVaultRepository>();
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
