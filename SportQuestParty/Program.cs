using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using SportQuestParty.Data;
using SportQuestParty.Hubs;
using SportQuestParty.Services;
using SportQuestParty.Services.Game;

var builder = WebApplication.CreateBuilder(args);

// ---------- Database (SQL Server – change the connection string in appsettings.json)
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// ---------- MVC + JSON API (IgnoreCycles so navigation properties don't loop)
builder.Services.AddControllersWithViews()
    .AddJsonOptions(o =>
    {
        o.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
        o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

// ---------- Login with cookies (roles: Admin / Player)
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/Account/Login";
        o.AccessDeniedPath = "/Account/AccessDenied";
        o.ExpireTimeSpan = TimeSpan.FromDays(7);
        o.SlidingExpiration = true;
    });

// ---------- Real-time game (SignalR)
builder.Services.AddSignalR();
builder.Services.AddSingleton<GameRoomManager>();
builder.Services.AddScoped<MatchResultService>();

var app = builder.Build();

// ---------- Create the database on first run + fill demo data
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    db.Database.EnsureCreated();
    DbSeeder.Seed(db);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}

// NOTE: no UseHttpsRedirection on purpose – phones on the same Wi-Fi/hotspot connect
// with plain http://<laptop-ip>/ during the demo, which avoids certificate warnings.
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapHub<GameHub>("/hubs/game");

app.Run();
