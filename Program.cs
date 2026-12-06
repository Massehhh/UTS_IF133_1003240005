using Microsoft.EntityFrameworkCore;
using UTS_IF133.Data;
using UTS_IF133.Middleware;

var builder = WebApplication.CreateBuilder(args);

// EF Core + SQLite (connection string dari appsettings.json)
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddControllers();

// Swagger / OpenAPI
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Error handling terpusat (ProblemDetails)
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

var app = builder.Build();

app.UseExceptionHandler();   // tangkap exception tak terduga -> 500 ProblemDetails
app.UseStatusCodePages();    // 404/405 dll tanpa body -> ProblemDetails

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();

    // Endpoint khusus untuk bukti uji 500 (hanya Development)
    app.MapGet("/api/debug/error", IResult () =>
        throw new InvalidOperationException("Simulasi error internal - detail ini TIDAK boleh sampai ke client"));
}

app.MapControllers();

app.Run();
