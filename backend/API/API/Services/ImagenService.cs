using API.Util;

namespace API.Services;

/// <summary>
/// Guarda las imágenes que suben los usuarios administrativos (PNG o JPG, máximo 2 MB) en una carpeta
/// del servidor; la base de datos solo almacena la ruta.
/// </summary>
/// <param name="configuration">Objeto que nos permite acceder a la variables de entorno</param>
/// <param name="environment">Objeto que nos permite acceder a la configuracion del entorno</param>
public sealed class ImagenService(IConfiguration configuration, IHostEnvironment environment)
{
    public const string CarpetaNoticias = "noticias";
    public const long TamanoMaximoBytes = 2 * 1024 * 1024;

    private const string PrefijoRuta = "/api/uploads/";

    // Firma que tienen los archivos .PNG al princpio, son numero en hexadecimal que cada uno representa un byte
    private static readonly byte[] FirmaPng = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly byte[] FirmaJpg = [0xFF, 0xD8, 0xFF];

    private string RutaCarpetaUploads => ObtenerRutaCarpetaUploads(configuration, environment.ContentRootPath); // ContentRootPath en done esta el archivo .csproj

    /// <summary>
    /// Indica si la ruta tiene exactamente el formato que genera <see cref="GuardarAsync"/>
    /// (/api/uploads/{carpeta}/{32 hexadecimales}.png|jpg). Impide guardar rutas arbitrarias.
    /// </summary>
    /// <param name="carpeta">La carpeta en donde queremos guardar el archivo</param>
    /// <param name="ruta">La ruta que vamos a verificar</param>
    /// <returns>Verdadero si la ruta es valida, falso de lo contrario</returns>
    public static bool EsRutaValida(string ruta, string carpeta)
    {
        var prefijo = $"{PrefijoRuta}{carpeta}/";
        return ruta.StartsWith(prefijo, StringComparison.Ordinal)
            && PatronesRegulares.NombreValido.IsMatch(ruta[prefijo.Length..]);
    }

    /// <summary>
    /// Valida y guarda la imagen. Devuelve la ruta pública, o el mensaje de error si el archivo no sirve.
    /// El tipo se determina por los primeros bytes del archivo, no por su nombre ni por su Content-Type.
    /// </summary>
    /// <param name="archivo">El archivo que queremos guardar</param>
    /// <param name="carpeta">La carpeta en done se guardara el archivo</param>
    /// <returns>Una tupla con dos valores: la ruta en donde se guardo y un mensaje de error si es necesario</returns>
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

        byte[] cabecera = new byte[FirmaPng.Length]; // Crea un array de bytes con ceros con el mismo tamanio de la firma de los png
        int cantidadBytesLeidos;
        // Using funciona para todos los objetos que implemente IDisposable que es una interfaz para objetos que usan recursos que hay que librear, siempre libera el
        // bloque los recursos cuando termina el bloque de codigo
        await using (Stream? lectura = archivo.OpenReadStream())
        {
            cantidadBytesLeidos = await lectura.ReadAtLeastAsync(
                cabecera, cabecera.Length, throwOnEndOfStream: false, cancellationToken);
        }

        var extension = DetectarExtension(cabecera, cantidadBytesLeidos);
        if (extension is null)
        {
            return (null, "La imagen debe ser PNG o JPG.");
        }

        var rutaDirectorio = Path.Combine(RutaCarpetaUploads, carpeta);
        Directory.CreateDirectory(rutaDirectorio);

        var nombreArchivo = $"{Guid.NewGuid():N}{extension}";
        await using (var destino = File.Create(Path.Combine(rutaDirectorio, nombreArchivo)))
        {
            await archivo.CopyToAsync(destino, cancellationToken);
        }

        return ($"{PrefijoRuta}{carpeta}/{nombreArchivo}", null);
    }

    /// <summary>
    /// Lee el archivo de una imagen ya guardada. Devuelve null si la ruta no tiene el formato válido
    /// o el archivo no existe; así nunca se lee nada fuera de la carpeta de imágenes.
    /// </summary>
    /// <param name="carpeta">La carpeta en donde encuentra el archivo que deseamos leer</param>
    /// <param name="ruta"></param>
    /// <returns>Una Task con un array de bytes adentro con el contenido del archivo que queremos leer</returns>
    public async Task<byte[]?> LeerAsync(
        string ruta, string carpeta, CancellationToken cancellationToken = default)
    {
        if (!EsRutaValida(ruta, carpeta))
        {
            return null;
        }

        var nombreArchivo = ruta[$"{PrefijoRuta}{carpeta}/".Length..]; // Mide cuantos caracteres tiene tiene el sufijo junto con la carpeta y obtiene desde ahi hasta el final, o sea el nombre del archivo
        var rutaCompletaArchivo = Path.Combine(RutaCarpetaUploads, carpeta, nombreArchivo);

        return File.Exists(rutaCompletaArchivo) ? await File.ReadAllBytesAsync(rutaCompletaArchivo, cancellationToken) : null;
    }
    
    /// <summary>
    /// Detecta cual es el formato del archivo
    /// </summary>
    /// <param name="cabecera">Array de bytes con la cabecera del archivo</param>
    /// <param name="cantidadBytesLeidos">La cantidad de bytes que leyo el stream</param>
    /// <returns>La extension en String con el . incluido</returns>
    private static string? DetectarExtension(byte[] cabecera, int cantidadBytesLeidos)
    {
        if (cantidadBytesLeidos >= FirmaPng.Length && cabecera.AsSpan(0, FirmaPng.Length).SequenceEqual(FirmaPng))
        {
            return ".png";
        }

        if (cantidadBytesLeidos >= FirmaJpg.Length && cabecera.AsSpan(0, FirmaJpg.Length).SequenceEqual(FirmaJpg))
        {
            return ".jpg";
        }

        return null;
    }

    /// <summary>
    /// Obtenemos la ruta en done se van a guardar las imagenes
    /// </summary>
    /// <param name="configuration">El objeto que te permite acceder a variables de entorno</param>
    /// <param name="contentRootPath">La ruta raiz del proyecto es donde esta el archivo .csproj</param>
    /// <returns>La ruta de la carpeta Uploads en formato String</returns>
    public static string ObtenerRutaCarpetaUploads(IConfiguration configuration, string contentRootPath) =>
        Path.GetFullPath(configuration["Uploads:Ruta"] ?? Path.Combine(contentRootPath, "uploads"));
}
