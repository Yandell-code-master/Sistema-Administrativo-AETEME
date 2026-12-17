using System.Text;
using API.Data;
using API.Models;
using API.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.IdentityModel.Tokens;
using System.Threading.RateLimiting;
using API.Util;
using API.Interfaces;
using API.Options;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

builder.Services.AddDbContext<AetemeDbContext>(options => options.UseNpgsql(connectionString));

builder.Services.AddScoped<TokenService>();
builder.Services.AddSingleton<CookieManager>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<NoticiaService>();
builder.Services.AddScoped<ImagenService>();
builder.Services.AddScoped<NoticiaPdfService>();

// Publica automáticamente las noticias programadas cuando llega su fecha.
builder.Services.AddHostedService<PublicacionProgramadaWorker>();

// Aqui configuramos en el contenedor de dependencias que cuando se pida un IOptions<EmailOptions> nos devuelva un objeto con todo lo que se encontro en las variables
// de entorno en la seccion de "Email"
builder.Services.Configure<EmailOptions>(builder.Configuration.GetSection(EmailOptions.SectionName));
builder.Services.AddScoped<IEmailSender, SmtpEmailSender>();
builder.Services.AddScoped<RegistroService>();
builder.Services.AddScoped<UsuariosService>();

var jwtKey = builder.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKey) || jwtKey.Length < 32)
{
    throw new InvalidOperationException("Jwt:Key debe configurarse con al menos 32 caracteres.");
}

var emailOptions = builder.Configuration.GetSection(EmailOptions.SectionName).Get<EmailOptions>() ?? new EmailOptions();
emailOptions.EnsureValid(builder.Environment.IsProduction());

// Se crea la autenticacion con JWT
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"] ?? "AETEME",
            ValidateAudience = true,
            ValidAudience = builder.Configuration["Jwt:Audience"] ?? "AETEME-Web",
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero,
            RoleClaimType = "rol"
        };

        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                if (string.IsNullOrEmpty(context.Token) &&
                    context.Request.Cookies.TryGetValue("aeteme_access", out var accessToken))
                {
                    context.Token = accessToken;
                }

                return Task.CompletedTask;
            }
        };
    });


builder.Services.AddAuthorization();

builder.Services.AddRateLimiter(options =>
{
    // Respuesta estándar cuando se supera el límite (por defecto sería 503).
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    // Endpoints públicos: el límite se lleva por dirección IP.
    options.AddPolicy("publico", httpContext => RateLimitPartition.GetFixedWindowLimiter(
        httpContext.Connection.RemoteIpAddress?.ToString() ?? "anonimo",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 60,
            Window = TimeSpan.FromMinutes(1),
            QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
            QueueLimit = 0
        }));
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, cancellationToken) =>
    {
        context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        context.HttpContext.Response.ContentType = "application/json";

        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            var seconds = Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds));
            context.HttpContext.Response.Headers.RetryAfter =
                seconds.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        await context.HttpContext.Response.WriteAsync(
            "{\"mensaje\":\"Demasiadas solicitudes. Intente de nuevo más tarde.\"}",
            cancellationToken);
    };

    options.AddFixedWindowLimiter("auth", limiter =>
    {
        limiter.PermitLimit = 10;
        limiter.Window = TimeSpan.FromMinutes(1);
        limiter.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        limiter.QueueLimit = 0;
    });

    options.AddFixedWindowLimiter("auth-renovacion", limiter =>
    {
        limiter.PermitLimit = 60;
        limiter.Window = TimeSpan.FromMinutes(1);
        limiter.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        limiter.QueueLimit = 0;
    });

    options.AddFixedWindowLimiter("registro", limiter =>
    {
        limiter.PermitLimit = 10;
        limiter.Window = TimeSpan.FromMinutes(1);
        limiter.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        limiter.QueueLimit = 0;
    });

    options.AddFixedWindowLimiter("auth-verificacion", limiter =>
    {
        limiter.PermitLimit = 10;
        limiter.Window = TimeSpan.FromMinutes(1);
        limiter.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        limiter.QueueLimit = 0;
    });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// Imágenes subidas por el sistema (noticias, y más adelante logotipos). Bajo /api para que el proxy de Vite las alcance.
var carpetaUploads = ImagenService.ObtenerRutaCarpetaUploads(app.Configuration, app.Environment.ContentRootPath);
Directory.CreateDirectory(carpetaUploads);
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(carpetaUploads),
    RequestPath = "/api/uploads",
    OnPrepareResponse = contexto => contexto.Context.Response.Headers["X-Content-Type-Options"] = "nosniff"
});

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

await AplicarMigracionesYInicializarAsync(app);

app.Run();


// Esto crea al usuario inicial superadministrador en el caso de que no exista
static async Task AplicarMigracionesYInicializarAsync(WebApplication app)
{
    using var scope = app.Services.CreateScope();
    var services = scope.ServiceProvider;
    var logger = services.GetRequiredService<ILogger<Program>>();
    var db = services.GetRequiredService<AetemeDbContext>();

    try
    {
        // Creamos las migraciones en el caso de estar en desarrollo.
        if (app.Environment.IsDevelopment())
        {
            await db.Database.MigrateAsync();
        }

        // Las migraciones se aplican manualmente con `dotnet dotnet-ef database update` cuando estamos en produccion.
        var seedEmail = app.Configuration["SeedSuperAdmin:Correo"] ?? "superadmin@gmail.com";
        var seedPassword = app.Configuration["SeedSuperAdmin:Password"];
        if (app.Environment.IsDevelopment() && !string.IsNullOrWhiteSpace(seedPassword))
        {
            if (!await db.Usuarios.AnyAsync(u => u.Correo == seedEmail))
            {
                var (hash, salt) = PasswordHasher.Hash(seedPassword);
                db.Usuarios.Add(new Usuario
                {
                    Rol = RolUsuario.SuperAdministrador,
                    NombreCompleto = "Super Administrador AETEME",
                    Correo = seedEmail,
                    ContrasenaHash = hash,
                    ContrasenaSalt = salt,
                    CorreoVerificado = true,
                    Activo = true,
                    FechaCreacion = DateTime.UtcNow
                });

                await db.SaveChangesAsync();
                logger.LogInformation("SuperAdministrador inicial creado para {Correo}", seedEmail);
            }
        }

        // Categorías de noticias sugeridas en el diseño de datos; solo se cargan si el catálogo está vacío.
        await NoticiasSeed.SembrarCategoriasAsync(db, logger);

        // Noticias de ejemplo para desarrollo; solo se cargan si la tabla está vacía.
        if (app.Environment.IsDevelopment())
        {
            await NoticiasSeed.SembrarNoticiasDeEjemploAsync(db, logger);
        }
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "No se pudo inicializar la base de datos.");
        throw;
    }
}
