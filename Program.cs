using Microsoft.EntityFrameworkCore;
using Recording_Studio_System.Components;
using RecordingStudioSystem.Data;
using RecordingStudioSystem.Services;


AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

builder.Services.AddHostedService<MonthlyMaintenanceService>();


builder.Services.AddScoped<BookingService>();
builder.Services.AddScoped<ManagerService>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<ProfileService>();
builder.Services.AddScoped<CurrentUserService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    try
    {
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await SeedData.EnsureSeededAsync(db);
        ExtentLoader.Load(db);
    }
    catch (Exception ex)
    {
        app.Logger.LogWarning(ex, "Database init skipped: not available or seed failed.");
    }
}


if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);

    app.UseHsts();
}

app.UseHttpsRedirection();


app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();