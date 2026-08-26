using System.Text;
using AspNetCoreRateLimit;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Serilog;
using SmartTaskManagement.API.Extensions;
using SmartTaskManagement.API.Middleware;
using SmartTaskManagement.Application.Mappings;
using SmartTaskManagement.Infrastructure;
using SmartTaskManagement.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

// ---------- Serilog ----------
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.File("logs/log-.txt", rollingInterval: RollingInterval.Day)
    .CreateLogger();
builder.Host.UseSerilog();

// ---------- Services ----------
builder.Services.AddAppValidation();
builder.Services.AddControllers(options =>
{
    // Runs the matching FluentValidation validator (if any) before every action executes.
    options.Filters.AddService<SmartTaskManagement.API.Extensions.ValidationFilter>();
})
.AddJsonOptions(options =>
{
    // Serialize enums (TaskStatus, TaskPriority, UserRole) as their string names
    // ("Medium") instead of the default integer value (2). This matches the
    // Angular frontend's string-literal types and keeps API payloads self-documenting.
    options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
});

builder.Services.AddAutoMapper(cfg => { }, typeof(MappingProfile));
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Smart Task Management System API", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter: Bearer {your JWT token}"
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" } },
            Array.Empty<string>()
        }
    });
});

// ---------- JWT Authentication ----------
var jwtSection = builder.Configuration.GetSection("Jwt");
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtSection["Issuer"],
        ValidAudience = jwtSection["Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(Convert.FromBase64String(jwtSection["Secret"]!)),
        ClockSkew = TimeSpan.FromSeconds(30)
    };
});
builder.Services.AddAuthorization();

// ---------- CORS ----------
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();
builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
        policy.WithOrigins(allowedOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials());
});

// ---------- Rate limiting ----------
builder.Services.AddMemoryCache();
builder.Services.Configure<IpRateLimitOptions>(options =>
{
    options.GeneralRules = new List<RateLimitRule>
    {
        new() { Endpoint = "*", Period = "1m", Limit = 100 },
        new() { Endpoint = "post:/api/auth/login", Period = "1m", Limit = 10 },
        new() { Endpoint = "post:/api/auth/register", Period = "1h", Limit = 10 }
    };
});
builder.Services.AddInMemoryRateLimiting();
builder.Services.AddSingleton<IRateLimitConfiguration, RateLimitConfiguration>();

// ---------- Health checks ----------
builder.Services.AddHealthChecks()
    .AddDbContextCheck<AppDbContext>();

var app = builder.Build();

// ---------- Middleware pipeline ----------
app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseSerilogRequestLogging();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseIpRateLimiting();
app.UseCors("Frontend");
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health");

//// Apply pending migrations automatically on startup in Development for convenience.
//if (app.Environment.IsDevelopment())
//{
//    using var scope = app.Services.CreateScope();
//    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
//    db.Database.Migrate();
//}

app.Run();

// Exposed for WebApplicationFactory-based integration tests.
public partial class Program { }

//using System.Text;
//using AspNetCoreRateLimit;
//using Microsoft.AspNetCore.Authentication.JwtBearer;
//using Microsoft.AspNetCore.Mvc;
//using Microsoft.EntityFrameworkCore;
//using Microsoft.IdentityModel.Tokens;
//using Microsoft.OpenApi.Models;
//using Serilog;
//using SmartTaskManagement.API.Extensions;
//using SmartTaskManagement.API.Middleware;
//using SmartTaskManagement.Application.Mappings;
//using SmartTaskManagement.Infrastructure;
//using SmartTaskManagement.Infrastructure.Persistence;

//var builder = WebApplication.CreateBuilder(args);

//// ---------- Serilog ----------
//Log.Logger = new LoggerConfiguration()
//    .ReadFrom.Configuration(builder.Configuration)
//    .Enrich.FromLogContext()
//    .WriteTo.Console()
//    .WriteTo.File("logs/log-.txt", rollingInterval: RollingInterval.Day)
//    .CreateLogger();
//builder.Host.UseSerilog();

//// ---------- Services ----------
//builder.Services.AddAppValidation();
//builder.Services.AddControllers(options =>
//{
//    // Runs the matching FluentValidation validator (if any) before every action executes.
//    options.Filters.AddService<SmartTaskManagement.API.Extensions.ValidationFilter>();
//});

//builder.Services.AddAutoMapper(cfg => { }, typeof(MappingProfile));
//builder.Services.AddInfrastructure(builder.Configuration);

//builder.Services.AddEndpointsApiExplorer();
//builder.Services.AddSwaggerGen(c =>
//{
//    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Smart Task Management System API", Version = "v1" });
//    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
//    {
//        Name = "Authorization",
//        Type = SecuritySchemeType.Http,
//        Scheme = "Bearer",
//        BearerFormat = "JWT",
//        In = ParameterLocation.Header,
//        Description = "Enter: Bearer {your JWT token}"
//    });
//    c.AddSecurityRequirement(new OpenApiSecurityRequirement
//    {
//        {
//            new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" } },
//            Array.Empty<string>()
//        }
//    });
//});

//// ---------- JWT Authentication ----------
//var jwtSection = builder.Configuration.GetSection("Jwt");
//builder.Services.AddAuthentication(options =>
//{
//    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
//    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
//})
//.AddJwtBearer(options =>
//{
//    options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
//    options.TokenValidationParameters = new TokenValidationParameters
//    {
//        ValidateIssuer = true,
//        ValidateAudience = true,
//        ValidateLifetime = true,
//        ValidateIssuerSigningKey = true,
//        ValidIssuer = jwtSection["Issuer"],
//        ValidAudience = jwtSection["Audience"],
//        IssuerSigningKey = new SymmetricSecurityKey(Convert.FromBase64String(jwtSection["Secret"]!)),
//        ClockSkew = TimeSpan.FromSeconds(30)
//    };
//});
//builder.Services.AddAuthorization();

//// ---------- CORS ----------
//var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();
//builder.Services.AddCors(options =>
//{
//    options.AddPolicy("Frontend", policy =>
//        policy.WithOrigins(allowedOrigins)
//              .AllowAnyHeader()
//              .AllowAnyMethod()
//              .AllowCredentials());
//});

//// ---------- Rate limiting ----------
//builder.Services.AddMemoryCache();
//builder.Services.Configure<IpRateLimitOptions>(options =>
//{
//    options.GeneralRules = new List<RateLimitRule>
//    {
//        new() { Endpoint = "*", Period = "1m", Limit = 100 },
//        new() { Endpoint = "post:/api/auth/login", Period = "1m", Limit = 10 },
//        new() { Endpoint = "post:/api/auth/register", Period = "1h", Limit = 10 }
//    };
//});
//builder.Services.AddInMemoryRateLimiting();
//builder.Services.AddSingleton<IRateLimitConfiguration, RateLimitConfiguration>();

//// ---------- Health checks ----------
//builder.Services.AddHealthChecks()
//    .AddDbContextCheck<AppDbContext>();

//var app = builder.Build();

//// ---------- Middleware pipeline ----------
//app.UseMiddleware<ExceptionHandlingMiddleware>();
//app.UseSerilogRequestLogging();

//if (app.Environment.IsDevelopment())
//{
//    app.UseSwagger();
//    app.UseSwaggerUI();
//}

//app.UseHttpsRedirection();
//app.UseIpRateLimiting();
//app.UseCors("Frontend");
//app.UseAuthentication();
//app.UseAuthorization();

//app.MapControllers();
//app.MapHealthChecks("/health");

//// Apply pending migrations automatically on startup in Development for convenience.
////if (app.Environment.IsDevelopment())
////{
////    using var scope = app.Services.CreateScope();
////    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
////    db.Database.Migrate();
////}

//app.Run();

//// Exposed for WebApplicationFactory-based integration tests.
//public partial class Program { }
