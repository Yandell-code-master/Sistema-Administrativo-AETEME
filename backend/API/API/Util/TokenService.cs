using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using API.Data;
using API.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace API.Util;

/// <summary>
/// Encargada de emitir y validar tanto el Access Token como el Refresh Token
/// </summary>
/// <param name="db">Contexto de la base de datos</param>
/// <param name="configuration">Objeto que me permite acceder a variables de entorno</param>
public sealed class TokenService(
    IConfiguration configuration,
    AetemeDbContext db)
{
    public static readonly TimeSpan AccessTokenLifetime = TimeSpan.FromMinutes(15);
    public static readonly TimeSpan RefreshTokenSlidingLifetime = TimeSpan.FromMinutes(30);
    private const int HorasExpiracionTokenVerificacionCorreo = 24;


    /// <summary>
    /// Genera el access token
    /// </summary>
    /// <param name="usuario"></param>
    /// <returns>Recibimos el access token, que viene en base 64</returns>
    public string GenerateAccessToken(Usuario usuario)
    {
        var key = GetSigningKey();
        var now = DateTime.UtcNow;

        // Datos que viajan en el JWT 
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, usuario.IdUsuario.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, usuario.Correo),
            new Claim("rol", usuario.Rol.ToString()),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()) // Identificado unico para cada JWT 
        };

        // Instrucciones para fabricar el JWT
        var descriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Issuer = configuration["Jwt:Issuer"] ?? "AETEME",
            Audience = configuration["Jwt:Audience"] ?? "AETEME-Web",
            IssuedAt = now,
            NotBefore = now,
            Expires = now.Add(AccessTokenLifetime),
            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
        };

        JwtSecurityTokenHandler handler = new JwtSecurityTokenHandler();

        return handler.WriteToken( handler.CreateToken(descriptor) );
    }

    /// <summary>
    /// Crea el refresh token, este token lo crea un base 64 cuando nos lo da en string, esto evita problemas de caracteres especiales.
    /// </summary>
    /// <returns>Una tupla con el token en string, con el hash del mismo y la fecha de expiracion</returns>
    public (string Token, byte[] Hash, DateTime FechaExpiracion) GenerateRefreshToken()
    {
        var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64)); 
        return (token, Hash(token), DateTime.UtcNow.Add(RefreshTokenSlidingLifetime));
    }
    
    /// <summary>
    /// Nos permite hashear un token
    /// </summary>
    /// <param name="token">Token el cual sera hasheado</param>
    /// <returns>Un array de bytes que representa el token hasheado</returns>
    public static byte[] Hash(string token) => SHA512.HashData(Encoding.UTF8.GetBytes(token));

    /// <summary>
    /// Valida un AccesToken y ademas y te devuelve con out el id del usuario que posee ese token
    /// </summary>
    /// <param name="token">El token que deseamos validar</param>
    /// <param name="idUsuario">El id del usuario que posee el token</param>
    /// <returns>Verdadero si el token es valido, falso de lo contrario</returns>
    public bool TryValidateAccessToken(string token, out int idUsuario) // out te pemrite asignar un valor a una variable externa
    {
        idUsuario = 0;
        var key = GetSigningKey();

        // Creamos reglas de validacion
        TokenValidationParameters reglasValidacion = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = configuration["Jwt:Issuer"] ?? "AETEME",
            ValidateAudience = true,
            ValidAudience = configuration["Jwt:Audience"] ?? "AETEME-Web",
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = key,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };

        try
        {
            // Principal son las claims del JWT
            var principal = new JwtSecurityTokenHandler().ValidateToken(token, reglasValidacion, out _);

            var sub = principal.FindFirstValue(JwtRegisteredClaimNames.Sub);
            return int.TryParse(sub, out idUsuario);
        }
        catch (SecurityTokenException)
        {
            return false;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    /// <summary>
    /// Nos proporciana la clave la cual se combinara con los datos del JWT para generar la firma.
    /// </summary>
    /// <returns>Devuelve la clave en un obejto de tipo clave simetrica</returns>
    private SymmetricSecurityKey GetSigningKey()
    {
        var secret = configuration["Jwt:Key"];

        // Valida que la clave sea suficientemente segura antes de usuarla
        if (string.IsNullOrWhiteSpace(secret) || secret.Length < 32)
        {
            throw new InvalidOperationException(
                "Jwt:Key debe configurarse con al menos 32 caracteres.");
        }

        // Por ultimo lo envolvemos en un objeto que le dice al generador de JWT que tipo de clave es
        return new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
    }

    /// <summary>
    /// Generamos un token para verificar el correo
    /// </summary>
    /// <returns>Una tupla con tres valores, el token en texto plano, el hash en bytes y la fecha de expiracion del mismo</returns>
    public static (string Token, byte[] Hash, DateTime Expiracion) GenerarTokenVerificacionCorreo()
    {
        var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64))
            .Replace("+", "-")
            .Replace("/", "_")
            .TrimEnd('=');
        var hash = TokenService.Hash(token);
        return (token, hash, DateTime.UtcNow.AddHours(HorasExpiracionTokenVerificacionCorreo));
    }

    /// <summary>
    /// Invalida todos los tokensde un usuario especifico, esto lo hace poniendole una fecha de uso
    /// </summary>
    /// <param name="idUsuario">ID del usuario al que deseamos invalidarle los tokens</param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    public async Task InvalidarTokensVerificacionCorreoActivosAsync(int idUsuario, CancellationToken cancellationToken)
    {
        var ahora = DateTime.UtcNow;
        var activos = await db.TokensVerificacionCorreo
            .Where(t => t.IdUsuario == idUsuario && t.FechaUso == null && t.FechaExpiracion > ahora)
            .ToListAsync(cancellationToken);
        foreach (var token in activos)
        {
            token.FechaUso = ahora;
        }
    }

    /// <summary>
    /// Revoca los refresh tokens activos de un usuario. No guarda los cambios: el llamador decide cuándo hacerlo.
    /// </summary>
    /// <param name="idUsuario">ID del usuario al que se le cierran las sesiones</param>
    /// <param name="hashAConservar">Hash del refresh token que no se debe revocar (la sesión actual), o null para revocar todos</param>
    public async Task RevocarRefreshTokensAsync(
        int idUsuario, CancellationToken cancellationToken, byte[]? hashAConservar = null)
    {
        var consulta = db.RefreshTokens.Where(t => t.IdUsuario == idUsuario && !t.Revocado);
        if (hashAConservar is not null)
        {
            consulta = consulta.Where(t => t.TokenHash != hashAConservar);
        }

        foreach (var token in await consulta.ToListAsync(cancellationToken))
        {
            token.Revocado = true;
        }
    }
}
