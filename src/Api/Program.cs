using System.Text.Encodings.Web;
using System.Text.Json;
using Api.Endpoints;
using Api.Errors;
using Api.Validation;
using Core.Abstractions;
using FluentValidation;
using Infrastructure;
using Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;
using TarasPavliukOrderApp.Contracts;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();                             // помилки у форматі ProblemDetails (RFC 9457)
builder.Services.AddExceptionHandler<DomainExceptionHandler>();   // DomainException -> 409
builder.Services.AddScoped<IValidator<SaveOrderRequest>, SaveOrderRequestValidator>();

// Лаба 11: рядок підключення ConnectionStrings:AppDb; відносний шлях — від папки застосунку
var rawConnection = builder.Configuration.GetConnectionString("AppDb") ?? "Data Source=data/app.db";
var dbConnection = new SqliteConnectionStringBuilder(rawConnection);

if (!Path.IsPathRooted(dbConnection.DataSource))
    dbConnection.DataSource = Path.GetFullPath(
        Path.Combine(builder.Environment.ContentRootPath, dbConnection.DataSource));

Directory.CreateDirectory(Path.GetDirectoryName(dbConnection.DataSource)!);   // створити data, якщо немає

// Лаба 11: SQLite через EF Core; контекст і сховище — Scoped, свої на кожен HTTP-запит
builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlite(dbConnection.ConnectionString));
builder.Services.AddScoped<IOrderStore, EfOrderStore>();

// Лаба 13: імена JSON — явно camelCase; кирилиця без \u-кодів
builder.Services.ConfigureHttpJsonOptions(o =>
{
    o.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    o.SerializerOptions.Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping;
});

// Лаба 12: CORS — браузерні запити дозволено лише з origin Web (Cors:WebOrigin).
// Потрібно для WASM; Interactive Server звертається до Api з сервера Web, і CORS його не стосується
var webOrigin = builder.Configuration["Cors:WebOrigin"] ?? "http://localhost:5090";
builder.Services.AddCors(o => o.AddPolicy("web", p => p.WithOrigins(webOrigin)
    .AllowAnyHeader()
    .AllowAnyMethod()));

var app = builder.Build();

app.Logger.LogInformation("SQLite database file: {DbPath}", dbConnection.DataSource);

// Лаба 11: у Development міграції застосовуються при запуску; у Production — командою dotnet ef database update
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.Migrate();
}

// Винятки -> ProblemDetails без stack trace: кривий JSON -> 400, решта -> 500
app.UseExceptionHandler(new ExceptionHandlerOptions
{
    StatusCodeSelector = ex => ex is BadHttpRequestException bad
        ? bad.StatusCode
        : StatusCodes.Status500InternalServerError
});
app.UseStatusCodePages();   // тіло ProblemDetails і для порожніх 404/405
app.UseCors("web");         // Лаба 12: CORS — обов'язково до маршрутів

// Документація і тестова аварія — лише в Development
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();               // /openapi/v1.json
    app.MapScalarApiReference();    // /scalar/v1
    app.MapGet("/debug/throw", () => { throw new InvalidOperationException("Тестова аварія"); });
}

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapOrders();

app.Run();
