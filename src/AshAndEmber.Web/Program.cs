using AshAndEmber.Web.Components;
using AshAndEmber.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// One game session per browser circuit (single-player, local saves).
builder.Services.AddScoped<GameSession>();

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}

app.UseStaticFiles();
app.UseAntiforgery();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
