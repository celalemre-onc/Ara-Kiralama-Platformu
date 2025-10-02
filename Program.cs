using Microsoft.EntityFrameworkCore;
using Proje406.Data;
using Proje406.Hubs; // <- ChatHub için gerekli
using System;

var builder = WebApplication.CreateBuilder(args);

// ?? DbContext ayarý
builder.Services.AddDbContext<Proje406DBContext>(options =>
    options.UseMySql(builder.Configuration.GetConnectionString("DefaultConnection"),
        new MySqlServerVersion(new Version(8, 0, 41))));

// ? SignalR servisini ekle
builder.Services.AddSignalR();

// ?? Session'ý aktif et
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30); // Oturum süresi
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// ?? MVC servisleri
builder.Services.AddControllersWithViews();

var app = builder.Build();

// ?? Hata yönetimi
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

// ? Session middleware burada etkinleþtirilmeli
app.UseSession();

app.UseAuthorization();

// ? SignalR Hub rotasýný tanýmla
app.MapHub<ChatHub>("/chathub");

// ?? Varsayýlan route
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
