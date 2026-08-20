using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Nearby.Api.Middleware;
using Nearby.Infrastructure;
using Nearby.Infrastructure.Auth;

var builder = WebApplication.CreateBuilder(args);

// Structured JSON logging (plan.md §12, constitution Principle X) — never free-text
// interpolated logs. Secrets/credentials/JWTs are never logged anywhere in this codebase.
builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole(options =>
{
    options.IncludeScopes = true;
    options.UseUtcTimestamp = true;
});

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddNearbyInfrastructure(builder.Configuration);

// JWT bearer authentication (plan.md §6, constitution Principle VI). SigningKey is never
// committed — see appsettings.json's "_comment" and JwtOptions' doc comment.
var jwtSection = builder.Configuration.GetSection(JwtOptions.SectionName);
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtSection["Issuer"],
            ValidateAudience = true,
            ValidAudience = jwtSection["Audience"],
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtSection["SigningKey"] ?? string.Empty)),
            ClockSkew = TimeSpan.Zero,
        };
    });
builder.Services.AddAuthorization();

// CORS (plan.md §15, §18) — restricted to the configured frontend origin(s); no wildcard.
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
const string CorsPolicyName = "NearbyFrontend";
builder.Services.AddCors(options =>
{
    options.AddPolicy(CorsPolicyName, policy =>
        policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod());
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Correlation-id middleware MUST run first so every subsequent stage — including the global
// exception handler below — can read it (plan.md §12, research.md #8).
app.UseMiddleware<CorrelationIdMiddleware>();

// Global exception-handling middleware wraps everything after it: no unhandled exception can
// reach the client without being translated into the standard error shape (plan.md §11).
app.UseMiddleware<GlobalExceptionHandlingMiddleware>();

app.UseHttpsRedirection();

app.UseCors(CorsPolicyName);

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

/// <summary>
/// Exposes the implicit Program class to WebApplicationFactory-based integration tests
/// (plan.md §14, tasks.md T047 etc.).
/// </summary>
public partial class Program;
