using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using QuestPDF.Infrastructure;
using ResuMatch.Application;
using ResuMatch.Infrastructure;
using Serilog;

// Configure QuestPDF community license (free for open-source / personal projects).
QuestPDF.Settings.License = LicenseType.Community;

// Initial bootstrap logger
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    Log.Information("Starting web host");
    var builder = WebApplication.CreateBuilder(args);

    // Full Serilog configuration from appsettings.json
    builder.Host.UseSerilog((context, services, configuration) => configuration
        .ReadFrom.Configuration(context.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext()
        .WriteTo.Console()
        .WriteTo.File("logs/app-.log", rollingInterval: RollingInterval.Day));

    // Add services to the container.
builder.Services.AddControllers();

// Configure CORS for the Vite React App
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend",
        policy => policy.WithOrigins("http://localhost:5173", "http://localhost:8081", "http://localhost:8080")
                        .AllowAnyMethod()
                        .AllowAnyHeader()
                        .AllowCredentials());
});

// Configure Database
var connString = builder.Configuration.GetConnectionString("Default");
if (string.IsNullOrEmpty(connString))
{
    builder.Services.AddDbContext<AppDbContext>(opt => opt.UseInMemoryDatabase("ResuMatchDb"));
}
else
{
    builder.Services.AddDbContext<AppDbContext>(opt => opt.UseNpgsql(connString));
}

// Bind the interface to the context
builder.Services.AddScoped<IAppDbContext>(provider => provider.GetRequiredService<AppDbContext>());

// Register Services
builder.Services.AddScoped<JwtService>();
builder.Services.AddScoped<LlmExecutor>();
builder.Services.AddScoped<ResumeAgent>();
builder.Services.AddScoped<CoverLetterAgent>();
builder.Services.AddSingleton<ResumeQualityValidator>();
builder.Services.AddScoped<ApplicationService>();

// Background job queue + SSE notifier (singletons — shared across all requests)
// Register the concrete type first so ApplicationProcessingService can get the Reader.
builder.Services.AddSingleton<ApplicationQueue>();
builder.Services.AddSingleton<IApplicationQueue>(sp => sp.GetRequiredService<ApplicationQueue>());
builder.Services.AddSingleton<IStatusNotifier, StatusNotifier>();
builder.Services.AddHostedService<StartupRecoveryService>();
builder.Services.AddHostedService<ApplicationProcessingService>();

// File generators — singleton because they are stateless after construction.
builder.Services.Configure<StorageOptions>(builder.Configuration.GetSection("Storage"));
builder.Services.AddSingleton<IResumeFileGenerator, ResumeFileGenerator>();
builder.Services.AddSingleton<ICoverLetterFileGenerator, CoverLetterFileGenerator>();

builder.Services.AddHttpClient<OpenRouterClient>(client =>
{
    client.Timeout = TimeSpan.FromMinutes(5);
});

var jwtSecret = builder.Configuration["Jwt:Key"];
var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret));
// Configure Authentication (JWT)
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(opt =>
    {
        opt.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = false,
            ValidateAudience = false,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = key
        };

        // Extract token from HttpOnly cookie
        opt.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var cookieToken = context.Request.Cookies["jwt"];
                if (!string.IsNullOrEmpty(cookieToken))
                {
                    context.Token = cookieToken;
                }
                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization();

// Swagger — use the classic Swashbuckle 6.x setup (downgrade approach)
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "ResuMatch API", Version = "v1" });

    // JWT Auth button in Swagger UI
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter your JWT token. Example: eyJhbGci..."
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

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "ResuMatch API v1");
        c.RoutePrefix = "swagger";
    });
}

app.UseHttpsRedirection();

app.UseCors("AllowFrontend");

app.UseAuthentication();
app.UseAuthorization();

    app.MapControllers();

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Host terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}
