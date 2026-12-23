using System.Text.Json.Serialization;
using Cinema;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.UseUrls("http://0.0.0.0:5000");

builder.Services.AddControllers(options =>
{
    // Отключает автоматическую проверку nullable-полей (чтобы не было 400 из-за BuyerEmail и др.)
    options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
})
.AddJsonOptions(o =>
{
    o.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
    o.JsonSerializerOptions.WriteIndented = true;
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(p =>
        p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());
});

var app = builder.Build();

// Логирование запросов в файл api.log
var logPath = Path.Combine(AppContext.BaseDirectory, "api.log");
app.Use(async (context, next) =>
{
    await next();
    var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {context.Request.Method} {context.Request.Path} -> {context.Response.StatusCode}{Environment.NewLine}";
    try { await File.AppendAllTextAsync(logPath, line); } catch { }
});

try
{
    DbInitializer.EnsureSeededAsync().GetAwaiter().GetResult();
    FullDatabaseImporter.ImportAllAsync().GetAwaiter().GetResult();
    Console.WriteLine("Инициализация БД и импорт Excel выполнены.");
}
catch (Exception ex)
{
    Console.WriteLine("Ошибка инициализации/импорта БД: " + ex.Message);
}

app.UseCors();

app.UseSwagger();
app.UseSwaggerUI();

app.MapControllers();

app.Run();