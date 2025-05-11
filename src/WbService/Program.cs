using Fwb.Core.Interfaces;
using Marking.Interfaces;
using Marking.Models;
using Marking.Services;
using Microsoft.EntityFrameworkCore;
using WbService.Application.Interfaces;
using WbService.Application.Services;
using WbService.Infrastructure.Data;
using WbService.Infrastructure.Services;
using WbService.Workers;
using WbService.Workers.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.SetMinimumLevel(LogLevel.Debug); 

// Add services to the container.
builder.Services.AddControllersWithViews();

// Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// DB context
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// Сервисы
builder.Services.AddScoped<IWbApiClient>(provider =>
{
    var token = Environment.GetEnvironmentVariable("Wb:Token")
                 ?? throw new InvalidOperationException("Wb_Token is not set");
    return new WbApiClient(token);
});

builder.Services.AddScoped<IShipmentService, ShipmentService>();
builder.Services.AddScoped<IBoxItemService, BoxItemService>();


//Custom services
builder.Services.AddHostedService<WbSyncWorker>();

// Настройка Kestrel перенесена после конфигурации builder
var port = Environment.GetEnvironmentVariable("PORT") ?? "8080";
builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenAnyIP(int.Parse(port));
});

var app = builder.Build();

var logger = app.Services.GetRequiredService<ILogger<Program>>();
logger.LogInformation("Wb:Token = {Token}", builder.Configuration["Wb:Token"]);
logger.LogInformation("DefaultConnection = {ConnStr}", builder.Configuration.GetConnectionString("DefaultConnection"));

// Middlewares
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}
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