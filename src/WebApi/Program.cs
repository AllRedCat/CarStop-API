using System.Text.Json;
using System.Text.Json.Serialization;
using CarStop.Application.Common.Models;
using CarStop.Application.Common.Security;
using CarStop.Infrastructure.Common;
using CarStop.WebApi.Middleware;
using CarStop.WebApi.Security;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCarStopInfrastructure(builder.Configuration);
builder.Services.AddCarStopAuthenticationAndAuthorization(builder.Configuration);

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy
            .AllowAnyOrigin()
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

builder.Services
    .AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var firstError = context.ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => string.IsNullOrWhiteSpace(e.ErrorMessage) ? "Dados de entrada inválidos." : e.ErrorMessage)
                .FirstOrDefault() ?? "Dados de entrada inválidos.";

            return new BadRequestObjectResult(new ErrorMessageResponse(firstError));
        };
    })
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.PropertyNameCaseInsensitive = true;
        options.JsonSerializerOptions.NumberHandling = JsonNumberHandling.AllowReadingFromString;
    });

builder.Services.AddHealthChecks();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "CarStop API",
        Version = "v1",
        Description = "CarStop Smart Parking, Digital Payments, and Urban Mobility API"
    });

    options.AddSecurityDefinition(AuthSchemes.Backoffice, new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Description = "Backoffice JWT Bearer token (admin | client | user)",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    });

    options.AddSecurityDefinition(AuthSchemes.AppUser, new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Description = "Mobile Driver App JWT Bearer token",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    });
});

var app = builder.Build();

app.UseMiddleware<GlobalExceptionMiddleware>();

app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "CarStop API v1");
});

app.UseCors();

app.UseWebSockets(new WebSocketOptions
{
    KeepAliveInterval = TimeSpan.FromSeconds(30)
});

app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health", new HealthCheckOptions
{
    ResponseWriter = async (context, report) =>
    {
        context.Response.ContentType = "application/json; charset=utf-8";
        var payload = JsonSerializer.Serialize(new
        {
            status = report.Status.ToString().ToLowerInvariant(),
            timestamp = DateTime.UtcNow
        });
        await context.Response.WriteAsync(payload);
    }
});

app.MapControllers();

app.Run();

public partial class Program;
