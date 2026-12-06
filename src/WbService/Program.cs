using Fwb.Core.Interfaces;
using Marking.Interfaces;
using Marking.Models;
using Marking.Services;
using Microsoft.EntityFrameworkCore;
using WbService.Application.Interfaces;
using WbService.Application.Services;
using WbService.Infrastructure.Data;
using WbService.Infrastructure.Services;
using WbService.Notification;
using WbService.Workers;
using WbService.Workers.Services;

var builder = WebApplication.CreateBuilder(args);

//builder.Services.AddAuthentication("MyCookieAuth")
//    .AddCookie("MyCookieAuth", options =>
//    {
//        options.LoginPath = "/Account/Login"; // страница входа
//    });

builder.Services.AddCors(options =>
{
    options.AddPolicy("Open", p =>
        p
            .AllowAnyOrigin()   // нет credentials!
            .AllowAnyHeader()
            .AllowAnyMethod()
            .WithExposedHeaders("Content-Type")); // если нужно
});

builder.Services.AddAuthorization();

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddHttpClient<WbSnapshotApi>()
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });

// Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// DB context
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration["DefaultConnection"]));

// Сервисы
builder.Services.AddScoped<IShipmentService, ShipmentService>();
builder.Services.AddScoped<IBoxItemService, BoxItemService>();

//Tg
builder.Services.AddScoped<TelegramService>();
builder.Services.AddScoped<PriceAlertService>();


//Custom services
builder.Services.AddScoped<WbImporter>();
builder.Services.AddSingleton<IWbApiClient>(_ =>
    new WbApiClient(builder.Configuration["WbToken"]));

//Notifications
builder.Services.AddScoped<WbService.Notification.Interfaces.ITelegramService, WbService.Notification.TelegramService>();
builder.Services.AddScoped<WbService.Notification.Interfaces.IEmailService, EmailService>();
builder.Services.AddScoped<WbService.Notification.Interfaces.IDbService, DbService>();


//Hosted
builder.Services.AddHostedService<TgWorker>();

// Настройка Kestrel перенесена после конфигурации builder
var port = Environment.GetEnvironmentVariable("PORT") ?? "8080";
builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenAnyIP(int.Parse(port));
    builder.Services.AddHostedService<WbSupplyWorker>();
    builder.Services.AddHostedService<WbStockWorker>();
    builder.Services.AddHostedService<WbSalesWorker>();
    var app = builder.Build();

    app.UseCors("Open");

    // Включаем аутентификацию и авторизацию
    app.UseAuthentication();
    app.UseAuthorization();

    // Middlewares
    if (!app.Environment.IsDevelopment())
    {
        app.UseExceptionHandler("/Home/Error");
        app.UseHsts();
    }

    //app.UseHttpsRedirection();
    app.UseStaticFiles();
    app.UseRouting();
    app.UseAuthorization();

    // Swagger
    app.UseSwagger();
    app.UseSwaggerUI();


    // Endpoints
    app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Sales}/{action=Index}/{id?}");

    app.Run();
});

