
using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Serilog;
using System.Security.Claims;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using TracePass.Application.Authentication;
using TracePass.Application.Common.Interfaces;
using TracePass.Application.Organizations;
using TracePass.Application.Users;
using TracePass.Infrastructure.Configuration;
using TracePass.Infrastructure.Data;
using TracePass.Infrastructure.Data.Seeding;
using TracePass.Infrastructure.Identity;
using TracePass.Infrastructure.Security;
using TracePass.Infrastructure.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(
            new JsonStringEnumConverter());
    }); builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "TracePass API",
        Version = "v1",
        Description = "Digital Product Passport & Compliance Platform API for Garment and Textile Exporters."
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter a valid JWT access token."
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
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

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services
    .AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        if (builder.Environment.IsDevelopment())
        {
            options.Password.RequiredLength = 3;
            options.Password.RequireDigit = false;
            options.Password.RequireLowercase = false;
            options.Password.RequireUppercase = false;
            options.Password.RequireNonAlphanumeric = false;
        }
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

var jwtSettings = builder.Configuration
    .GetSection(JwtSettings.SectionName)
    .Get<JwtSettings>()
    ?? throw new InvalidOperationException("JWT settings are missing.");

if (string.IsNullOrWhiteSpace(jwtSettings.Issuer) ||
    string.IsNullOrWhiteSpace(jwtSettings.Audience) ||
    string.IsNullOrWhiteSpace(jwtSettings.SecretKey))
{
    throw new InvalidOperationException(
        "JWT issuer, audience, and secret key must be configured.");
}

var signingKey = Encoding.UTF8.GetBytes(jwtSettings.SecretKey);

if (signingKey.Length < 32)
{
    throw new InvalidOperationException(
        "The JWT secret key must contain at least 32 bytes.");
}

builder.Services.AddSingleton(Microsoft.Extensions.Options.Options.Create(jwtSettings));
builder.Services.AddSingleton(jwtSettings);

builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme =
            JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme =
            JwtBearerDefaults.AuthenticationScheme;
        options.DefaultForbidScheme =
            JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtSettings.Issuer,

            ValidateAudience = true,
            ValidAudience = jwtSettings.Audience,

            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(signingKey),

            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),

            RoleClaimType = ClaimTypes.Role,
            NameClaimType = ClaimTypes.NameIdentifier
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdministratorOnly", policy =>
        policy.RequireRole(TracePassRoles.Administrator));

    options.AddPolicy("ManufacturerOnly", policy =>
        policy.RequireRole(TracePassRoles.Manufacturer));

    options.AddPolicy("SupplierOnly", policy =>
        policy.RequireRole(TracePassRoles.Supplier));

    options.AddPolicy("DistributorOnly", policy =>
        policy.RequireRole(TracePassRoles.Distributor));

    options.AddPolicy("BuyerOnly", policy =>
        policy.RequireRole(TracePassRoles.Buyer));

    options.AddPolicy("AuditorOnly", policy =>
        policy.RequireRole(TracePassRoles.Auditor));

    options.AddPolicy("ManufacturerOrAdmin", policy =>
        policy.RequireRole(TracePassRoles.Manufacturer, TracePassRoles.Administrator));

    options.AddPolicy("AuditorOrAdmin", policy =>
        policy.RequireRole(TracePassRoles.Auditor, TracePassRoles.Administrator));

    options.AddPolicy("SupplyChainActor", policy =>
        policy.RequireRole(
            TracePassRoles.Manufacturer,
            TracePassRoles.Supplier,
            TracePassRoles.Distributor,
            TracePassRoles.Administrator));

    options.AddPolicy("ManufacturerAuditorOrAdmin", policy =>
        policy.RequireRole(
            TracePassRoles.Manufacturer,
            TracePassRoles.Auditor,
            TracePassRoles.Administrator));
});

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateLogger();

builder.Host.UseSerilog();

builder.Services.AddValidatorsFromAssemblyContaining<LoginRequestValidator>();

builder.Services.AddScoped<
    ITracePassAuthenticationService,
    TracePassAuthenticationService>();

builder.Services.AddScoped<
    IOrganizationService,
    OrganizationService>();

builder.Services.AddScoped<
    IUserManagementService,
    UserManagementService>();

builder.Services.AddScoped<
    TracePass.Application.Materials.IMaterialService,
    TracePass.Infrastructure.Services.MaterialService>();

builder.Services.AddScoped<
    TracePass.Application.Suppliers.ISupplierService,
    TracePass.Infrastructure.Services.SupplierService>();

builder.Services.AddScoped<
    TracePass.Application.AuditLogs.IAuditLogService,
    TracePass.Infrastructure.Services.AuditLogService>();

builder.Services.AddScoped<
    TracePass.Application.Passports.IPassportCodeGenerator,
    TracePass.Infrastructure.Services.PassportCodeGenerator>();

builder.Services.AddScoped<
    TracePass.Application.Passports.IQrCodeImageGenerator,
    TracePass.Infrastructure.Services.QrCodeImageGenerator>();

builder.Services.AddScoped<
    TracePass.Application.Passports.IProductService,
    TracePass.Infrastructure.Services.ProductService>();

builder.Services.AddSingleton<
    TracePass.Application.Traceability.ITimelineMergeService,
    TracePass.Infrastructure.Services.TimelineMergeService>();

builder.Services.AddScoped<
    TracePass.Application.Traceability.ITraceabilityService,
    TracePass.Infrastructure.Services.TraceabilityService>();

builder.Services.AddSingleton<
    TracePass.Application.Certificates.IFileStorage,
    TracePass.Infrastructure.Services.LocalFileStorage>();

builder.Services.AddScoped<
    TracePass.Application.Certificates.ICertificateService,
    TracePass.Infrastructure.Services.CertificateService>();

builder.Services.AddSingleton<TracePass.Application.Compliance.IRuleEvaluator, TracePass.Application.Compliance.Evaluators.RequiredFieldsEvaluator>();
builder.Services.AddSingleton<TracePass.Application.Compliance.IRuleEvaluator, TracePass.Application.Compliance.Evaluators.CompositionTotals100Evaluator>();
builder.Services.AddSingleton<TracePass.Application.Compliance.IRuleEvaluator, TracePass.Application.Compliance.Evaluators.RequiredCertificateEvaluator>();
builder.Services.AddSingleton<TracePass.Application.Compliance.IRuleEvaluator, TracePass.Application.Compliance.Evaluators.CertificateValidEvaluator>();
builder.Services.AddSingleton<TracePass.Application.Compliance.IRuleEvaluator, TracePass.Application.Compliance.Evaluators.ClaimNeedsEvidenceEvaluator>();
builder.Services.AddSingleton<TracePass.Application.Compliance.IRuleEvaluator, TracePass.Application.Compliance.Evaluators.SupplierVerifiedEvaluator>();
builder.Services.AddSingleton<TracePass.Application.Compliance.IRuleEvaluator, TracePass.Application.Compliance.Evaluators.OriginDeclaredEvaluator>();
builder.Services.AddSingleton<TracePass.Application.Compliance.IRuleEvaluator, TracePass.Application.Compliance.Evaluators.TimelineConsistentEvaluator>();

builder.Services.AddScoped<
    TracePass.Application.Compliance.IComplianceService,
    TracePass.Infrastructure.Services.ComplianceService>();

builder.Services.AddScoped<
    TracePass.Application.Public.IPublicPassportService,
    TracePass.Infrastructure.Services.PublicPassportService>();

builder.Services.AddScoped<
    TracePass.Application.AuditLogs.IAuditLogQueryService,
    TracePass.Infrastructure.Services.AuditLogQueryService>();

builder.Services.AddSingleton<
    TracePass.Application.Operations.IEmailSender,
    TracePass.Infrastructure.Services.SmtpEmailSender>();

builder.Services.AddScoped<
    TracePass.Application.Operations.INotificationService,
    TracePass.Infrastructure.Services.NotificationService>();

builder.Services.AddScoped<
    TracePass.Application.Operations.IRecallService,
    TracePass.Infrastructure.Services.RecallService>();

builder.Services.AddScoped<
    TracePass.Application.Operations.IIncidentService,
    TracePass.Infrastructure.Services.IncidentService>();

builder.Services.AddScoped<
    TracePass.Application.Operations.IDashboardService,
    TracePass.Infrastructure.Services.DashboardService>();

builder.Services.AddScoped<
    TracePass.Application.Operations.IPdfReportService,
    TracePass.Infrastructure.Services.PdfReportService>();

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddFixedWindowLimiter("PublicPassport", limiterOptions =>
    {
        limiterOptions.PermitLimit = 60;
        limiterOptions.Window = TimeSpan.FromMinutes(1);
        limiterOptions.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        limiterOptions.QueueLimit = 0;
    });
});

builder.Services.AddValidatorsFromAssemblyContaining<
    OrganizationValidator>();

builder.Services.AddValidatorsFromAssemblyContaining<
    CreateUserValidator>();

builder.Services.AddValidatorsFromAssemblyContaining<
    TracePass.Application.Materials.CreateMaterialValidator>();

builder.Services.AddValidatorsFromAssemblyContaining<
    TracePass.Application.Suppliers.UpdateSupplierProfileValidator>();

builder.Services.AddHttpContextAccessor();

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? ["http://localhost:5173", "http://127.0.0.1:5173", "http://localhost:5174", "http://127.0.0.1:5174"];

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        policy.WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

builder.Services.AddScoped<ICurrentUser, CurrentUser>();

var app = builder.Build();

// Initialize the database's default Identity roles, administrator, and master data.
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;

    var roleManager =
        services.GetRequiredService<RoleManager<IdentityRole>>();

    var userManager =
        services.GetRequiredService<UserManager<ApplicationUser>>();

    var dbContext =
        services.GetRequiredService<ApplicationDbContext>();

    await IdentitySeeder.SeedAsync(
        roleManager,
        userManager,
        app.Configuration);

    var seedDemoData = app.Configuration.GetValue<bool?>("SeedDemoData") ?? app.Environment.IsDevelopment();

    if (seedDemoData && app.Environment.IsDevelopment())
    {
        var fileStorage = services.GetRequiredService<TracePass.Application.Certificates.IFileStorage>();
        await DemoDataSeeder.SeedAsync(dbContext, userManager, fileStorage);
    }
    else if (app.Environment.IsDevelopment())
    {
        await DemoDataSeeder.SeedUsersOnlyAsync(userManager);
    }
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "TracePass API v1");
        options.RoutePrefix = string.Empty;
    });
}
else
{
    app.UseHttpsRedirection();
}

app.UseMiddleware<TracePass.Api.Middleware.ExceptionHandlingMiddleware>();

app.UseCors("Frontend");

app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", async (ApplicationDbContext dbContext) =>
{
    var canConnect = await dbContext.Database.CanConnectAsync();

    return canConnect
        ? Results.Ok(new { status = "healthy", database = "connected" })
        : Results.Problem("Database connection failed");
});

app.MapControllers();

app.Run();
