using TollFee.Application.Calculations;
using TollFee.Domain;
using TollFee.Web.Components;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddSingleton<TollTariff>();
builder.Services.AddSingleton<SwedishTollCalendar>();
builder.Services.AddSingleton<TollCalculator>();
builder.Services.AddSingleton<CalculateDailyToll>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
