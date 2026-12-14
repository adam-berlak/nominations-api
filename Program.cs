using Microsoft.EntityFrameworkCore;
using NominationsApi.Data;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddOpenApi();

// Capture the test DB name once at startup so all requests within a test share one DB.
// A new GUID is generated each time Program.cs runs (once per WithWebHostBuilder call),
// giving each test its own isolated in-memory database.
var testDbName = Guid.NewGuid().ToString();

// Use the two-argument overload so IWebHostEnvironment is resolved from the runtime
// service provider rather than from builder.Environment, which is captured before
// WithWebHostBuilder("Testing") takes effect.
builder.Services.AddDbContext<NominationsDbContext>((serviceProvider, options) =>
{
    var env = serviceProvider.GetRequiredService<Microsoft.AspNetCore.Hosting.IWebHostEnvironment>();
    if (env.IsEnvironment("Testing"))
        options.UseInMemoryDatabase(testDbName);
    else
        options.UseSqlite(builder.Configuration.GetConnectionString("Nominations")
            ?? throw new InvalidOperationException("Connection string 'Nominations' not found."));
});

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader();
    });
});

var app = builder.Build();

app.UseCors();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.MapControllers();

if (!app.Environment.IsEnvironment("Testing"))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<NominationsDbContext>();

    // The AddScheduleRuns migration was once undiscoverable (its Designer file lacked
    // a .cs extension), so older databases got the ScheduleRuns table from a raw-SQL
    // workaround instead, with no migration-history row. Record the migration as applied
    // for those databases, otherwise Migrate() would fail with "table already exists".
    var existingTables = db.Database.SqlQueryRaw<int>("""
        SELECT COUNT(*) AS "Value" FROM sqlite_master
        WHERE type = 'table' AND name IN ('ScheduleRuns', '__EFMigrationsHistory')
        """).Single();
    if (existingTables == 2)
    {
        db.Database.ExecuteSqlRaw("""
            INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
            SELECT '20261121000000_AddScheduleRuns', {0}
            WHERE NOT EXISTS (
                SELECT 1 FROM "__EFMigrationsHistory"
                WHERE "MigrationId" = '20261121000000_AddScheduleRuns')
            """, Microsoft.EntityFrameworkCore.Infrastructure.ProductInfo.GetVersion());
    }

    db.Database.Migrate();
}

app.Run();

public partial class Program { }
