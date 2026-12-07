using MistakeVault.Components;
using MistakeVault.Services;

var builder = WebApplication.CreateBuilder(args);

// configure the port from the environment variable for deployment to Render.com
var port = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrEmpty(port))
    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// ---- Supabase & data layer ----
// grab the url and key from appsettings.Development.json (or env vars when deployed)
var url = builder.Configuration["Supabase:Url"];
var key = builder.Configuration["Supabase:Key"];
if (string.IsNullOrWhiteSpace(url) || string.IsNullOrWhiteSpace(key))
    throw new InvalidOperationException("Supabase:Url and Supabase:Key must be configured in appsettings.Development.json, user-secrets, or environment variables.");
var supabase = new Supabase.Client(url, key,
    new Supabase.SupabaseOptions { AutoConnectRealtime = false });
await supabase.InitializeAsync();
// one supabase client for the whole app, plus scoped repo/storage per tab
builder.Services.AddSingleton(supabase);
builder.Services.AddScoped<IVaultRepository, SupabaseVaultRepository>();
builder.Services.AddScoped<SupabaseStorageService>();

// per-tab state so different browser tabs don't step on each other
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
    if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("PORT")))
        app.UseHttpsRedirection();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);

app.UseAntiforgery();
app.UseStaticFiles();
app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
