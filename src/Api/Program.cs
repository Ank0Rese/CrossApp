using Api.Endpoints;
using Api.Infrastructure;
using Api.Validation;
using Contracts.Orders;
using Core.Abstractions;
using FluentValidation;
using Infrastructure;
using Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();

var webOrigin = builder.Configuration["Cors:WebOrigin"] ?? "http://localhost:5090";
builder.Services.AddCors(options =>
    options.AddPolicy("web", policy =>
        policy.WithOrigins(webOrigin)
            .AllowAnyHeader()
            .AllowAnyMethod()));

var rawConnection = builder.Configuration.GetConnectionString("AppDb") ?? "Data Source=data/app.db";
var csb = new SqliteConnectionStringBuilder(rawConnection);
if (!Path.IsPathRooted(csb.DataSource) && csb.DataSource != ":memory:")
{
    var fullPath = Path.Combine(builder.Environment.ContentRootPath, csb.DataSource);
    Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
    csb.DataSource = fullPath;
}

builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlite(csb.ConnectionString));
builder.Services.AddScoped<IOrderStore, EfOrderStore>();
builder.Services.AddSingleton<IValidator<SaveOrderRequest>, SaveOrderRequestValidator>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    if (app.Environment.IsDevelopment() && !EF.IsDesignTime)
        scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.Migrate();
}

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseCors("web");

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.MapGet("/health", () => TypedResults.Ok(new { status = "ok" })).WithTags("Health");
app.MapOrders();

app.Run();

public partial class Program;