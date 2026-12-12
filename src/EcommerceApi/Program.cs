using EcommerceApi.Data;
using EcommerceApi.Data.Interceptors;
using EcommerceApi.Data.Seeding;
using EcommerceApi.Filters;
using EcommerceApi.Middleware;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers(options =>
{
    options.Filters.Add<ActionTimingFilter>();
    options.Filters.Add<ActionLoggingFilter>();
    options.Filters.Add<ExceptionHandlingFilter>();
});
builder.Services.AddOpenApi();
builder.Services.AddSingleton<AuditInterceptor>();
builder.Services.AddSingleton<SoftDeleteInterceptor>();
builder.Services.AddDbContext<AppDbContext>((sp, options) =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Default") ?? "Data Source=ecommerce.db")
        // Order matters: soft delete first, so the audit stamp also sees the converted row as Modified.
        .AddInterceptors(sp.GetRequiredService<SoftDeleteInterceptor>(), sp.GetRequiredService<AuditInterceptor>()));

var app = builder.Build();

// Apply pending migrations, then seed the first-run data.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
    await StoreSeeder.SeedAsync(db);
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<RequestLoggingMiddleware>();
app.UseMiddleware<UnhandledExceptionMiddleware>();

app.UseAuthorization();
app.MapControllers();

app.Run();

public partial class Program;
