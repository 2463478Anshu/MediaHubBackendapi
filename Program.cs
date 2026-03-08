using DigContMngtAndSubsPtfrmApi;
using DigContMngtAndSubsPtfrmApi.Repositories;
using DigContMngtAndSubsPtfrmApi.Repositories.Interfaces;
using DigContMngtAndSubsPtfrmApi.Services;
using DigContMngtAndSubsPtfrmApi.Services.Interfaces;
using FluentValidation.AspNetCore;               // ✅ add
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Security.Claims;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// ✅ Controllers + FluentValidation + standardized 400 body
builder.Services
    .AddControllers()
    .AddFluentValidation(cfg =>
    {
        // This will auto-discover validators in the assembly
        cfg.RegisterValidatorsFromAssemblyContaining<DigContMngtAndSubsPtfrmApi.Validators.RegisterDtoValidator>();
    })
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var errors = context.ModelState
                .Where(k => k.Value?.Errors.Count > 0)
                .Select(k => new
                {
                    field = k.Key,
                    messages = k.Value!.Errors.Select(e => e.ErrorMessage)
                });

            return new BadRequestObjectResult(new
            {
                title = "Validation failed",
                status = StatusCodes.Status400BadRequest,
                type = "https://httpstatuses.com/400",
                errors
            });
        };
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddMemoryCache();

// Database
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// DI
builder.Services.AddScoped<IAuthRepository, AuthRepository>();
builder.Services.AddScoped<IJwtService, JwtService>();
builder.Services.AddScoped<ISubscriptionRepository, SubscriptionRepository>();
builder.Services.AddScoped<IEngagementRepository, EngagementRepository>();
builder.Services.AddScoped<IEngagementService, EngagementService>();
builder.Services.AddScoped<IAdminEngagementService, AdminEngagementService>();
builder.Services.AddScoped<ICreatorFollowRepository, CreatorFollowRepository>();
builder.Services.AddScoped<ICreatorFollowService, CreatorFollowService>();
builder.Services.AddScoped<IAdminMediaLibraryService, AdminMediaLibraryService>();

builder.Services.AddScoped<ISubscriptionService, SubscriptionService>();
// ✅ AuthService (we added earlier)
builder.Services.AddScoped<IAuthService, AuthService>();

// JWT
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,

            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]!)),

            NameClaimType = "sub",
            RoleClaimType = "role"
        };
    });

// Authorization (IsAdmin policy)
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("IsAdmin", policy =>
        policy.RequireAssertion(ctx =>
            ctx.User.Claims.Any(c =>
                (c.Type == ClaimTypes.Role || c.Type == "role" || c.Type == "roles")
                && string.Equals(c.Value, "Admin", StringComparison.OrdinalIgnoreCase))));
});

// CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowReactApp", policy =>
    {
        policy.WithOrigins("http://localhost:5173")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

// Swagger + JWT
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "DCMS API", Version = "v1" });

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme. Example: \"Authorization: Bearer {token}\"",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

// ✅ Global exception handler → ProblemDetails
app.UseExceptionHandler("/error");

// Correlation ID (optional)
app.Use(async (ctx, next) =>
{
    if (!ctx.Request.Headers.TryGetValue("X-Correlation-ID", out var id))
        id = Guid.NewGuid().ToString();

    ctx.Response.Headers["X-Correlation-ID"] = id!;
    await next();
});

app.Map("/error", (HttpContext http, IWebHostEnvironment env) =>
{
    var feature = http.Features.Get<IExceptionHandlerFeature>();
    var ex = feature?.Error;

    var problem = new ProblemDetails
    {
        Title = "An unexpected error occurred",
        Status = StatusCodes.Status500InternalServerError,
        Detail = env.IsDevelopment() ? ex?.ToString() : null,
        Instance = http.Request.Path,
        Type = "https://httpstatuses.com/500"
    };

    return Results.Problem(problem.Detail, problem.Instance, problem.Status, problem.Title, problem.Type);
});

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "DCMS API v1");
        c.DocumentTitle = "DCMS API Swagger";
    });
}

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseCors("AllowReactApp");
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();