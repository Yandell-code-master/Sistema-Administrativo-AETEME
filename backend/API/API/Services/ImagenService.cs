using System.Text.RegularExpressions;

namespace API.Services;

/// <summary>
/// Guarda las imágenes que suben los usuarios administrativos (PNG o JPG, máximo 2 MB) en una carpeta
/// del servidor; la base de datos solo almacena la ruta. Las sirve el middleware de archivos estáticos
/// bajo /api/uploads (así el proxy de Vite, que ya reenvía /api, también las cubre).
/// Pensado para reutilizarse en otros subsistemas con imágenes (por ejemplo, logotipos de patrocinadores).
/// </summary>
public sealed class ImagenService(IConfiguration configuration, IHostEnvironment environment)
{
    public const string CarpetaNoticias = "noticias";
    public const long TamanoMaximoBytes = 2 * 1024 * 1024;

    private const string PrefijoRuta = "/api/uploads/";

    private static readonly byte[] FirmaPng = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    // \z (y no $) para que un salto de línea al final no pase la validación.
    private static readonly Regex NombreValido = new(
        @"^[0-9a-f]{32}\.(png|jpg)\z", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private string CarpetaRaiz => ObtenerCarpetaRaiz(configuration, environment.ContentRootPath);

    /// <summary>Carpeta donde se guardan las imágenes. Se puede cambiar con la clave Uploads:Ruta.</summary>
    public static string ObtenerCarpetaRaiz(IConfiguration configuration, string contentRootPath) =>
        Path.GetFullPath(configuration["Uploads:Ruta"] ?? Path.Combine(contentRootPath, "uploads"));

    /// <summary>
    /// Indica si la ruta tiene exactamente el formato que genera <see cref="GuardarAsync"/>
    /// (/api/uploads/{carpeta}/{32 hexadecimales}.png|jpg). Impide guardar rutas arbitrarias.
    /// </summary>
    public static bool EsRutaValida(string ruta, string carpeta)
    {
        var prefijo = $"{PrefijoRuta}{carpeta}/";
        return ruta.StartsWith(prefijo, StringComparison.Ordinal)
            && NombreValido.IsMatch(ruta[prefijo.Length..]);
    }

    /// <summary>
    /// Valida y guarda la imagen. Devuelve la ruta pública, o el mensaje de error si el archivo no sirve.
    /// El tipo se determina por los primeros bytes del archivo, no por su nombre ni por su Content-Type.
    /// </summary>
    public async Task<(string? Ruta, string? Error)> GuardarAsync(
        IFormFile archivo, string carpeta, CancellationToken cancellationToken = default)
    {
        if (archivo.Length == 0)
        {
            return (null, "El archivo está vacío.");
        }

        if (archivo.Length > TamanoMaximoBytes)
        {
            return (null, "La imagen no puede superar los 2 MB.");
        }

        var cabecera = new byte[FirmaPng.Length];
        int leidos;
        await using (var lectura = archivo.OpenReadStream())
        {
            leidos = await lectura.ReadAtLeastAsync(
                cabecera, cabecera.Length, throwOnEndOfStream: false, cancellationToken);
        }

        var extension = DetectarExtension(cabecera, leidos);
        if (extension is null)
        {
            return (null, "La imagen debe ser PNG o JPG.");
        }

        var directorio = Path.Combine(CarpetaRaiz, carpeta);
        Directory.CreateDirectory(directorio);

        var nombre = $"{Guid.NewGuid():N}{extension}";
        await using (var destino = File.Create(Path.Combine(directorio, nombre)))
        {
            await archivo.CopyToAsync(destino, cancellationToken);
        }

        return ($"{PrefijoRuta}{carpeta}/{nombre}", null);
    }

    /// <summary>
    /// Lee el archivo de una imagen ya guardada. Devuelve null si la ruta no tiene el formato válido
    /// o el archivo no existe; así nunca se lee nada fuera de la carpeta de imágenes.
    /// </summary>
    public async Task<byte[]?> LeerAsync(
        string ruta, string carpeta, CancellationToken cancellationToken = default)
    {
        if (!EsRutaValida(ruta, carpeta))
        {
            return null;
        }

        var nombre = ruta[$"{PrefijoRuta}{carpeta}/".Length..];
        var archivo = Path.Combine(CarpetaRaiz, carpeta, nombre);

        return File.Exists(archivo) ? await File.ReadAllBytesAsync(archivo, cancellationToken) : null;
    }

    private static string? DetectarExtension(byte[] cabecera, int leidos)
    {
        if (leidos >= FirmaPng.Length && cabecera.AsSpan(0, FirmaPng.Length).SequenceEqual(FirmaPng))
        {
            return ".png";
        }

        if (leidos >= 3 && cabecera[0] == 0xFF && cabecera[1] == 0xD8 && cabecera[2] == 0xFF)
        {
            return ".jpg";
        }

        return null;
    }
}
