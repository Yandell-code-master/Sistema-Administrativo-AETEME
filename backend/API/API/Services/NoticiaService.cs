using API.Data;
using API.Dtos;
using API.Models;
using API.Util;
using Microsoft.EntityFrameworkCore;
using API.TipoRespuestas.RespuestasNoticias;

namespace API.Services;

/// <summary>
/// Clase que administra la logica de negocio de las noticias
/// </summary>
/// <param name="db">Objeto que contiene el contexto de la base de datos</param>
public sealed class NoticiaService(AetemeDbContext db)
{
    public const string Modulo = "Noticias";

    private const int TituloMin = 5;
    private const int TituloMax = 200;
    private const int CuerpoMin = 20;


    /* ---------- Categorías ---------- */

    /// <summary>Nombres de las categorías del catálogo, en orden alfabético.</summary>
    public async Task<IReadOnlyList<string>> ListarCategoriasAsync(CancellationToken cancellationToken = default)
    {
        return await db.CategoriasNoticia
            .AsNoTracking()
            .OrderBy(c => c.Nombre)
            .Select(c => c.Nombre)
            .ToListAsync(cancellationToken);
    }

    
    /// <summary>
    /// Lista las noticias para el panel administrativo, filtradas y paginadas. Las más recientes van primero.
    /// </summary>
    /// <param name="filtro">Término de búsqueda, categoría, estado, rango de fechas y paginación</param>
    /// <param name="cancellationToken">Permite cancelar la operación si la petición se aborta</param>
    /// <returns>La página solicitada junto con los totales</returns>
    public async Task<PaginaResponse<NoticiaListadoResponse>> ListarAsync(
        NoticiaFiltroRequest filtro, CancellationToken cancellationToken = default)
    {
        // Obtenemos la consulta completa con el filtro agregado
        var consulta = AplicarBusqueda(ConsultaBase(), filtro.Termino);

        if (!string.IsNullOrWhiteSpace(filtro.Categoria))
        {
            var categoria = filtro.Categoria.Trim();
            consulta = consulta.Where(n => n.CategoriaNoticia.Nombre == categoria);
        }

        if (!string.IsNullOrWhiteSpace(filtro.Estado))
        {
            if (filtro.Estado.Equals("Desactivada", StringComparison.OrdinalIgnoreCase))
            {
                consulta = consulta.Where(n => !n.Activo);
            }
            else if (EstadoNoticiaId.TryObtenerId(filtro.Estado, out var idEstado))
            {
                consulta = consulta.Where(n => n.Activo && n.IdEstadoNoticia == idEstado);
            }
        }

        consulta = AplicarRangoDeFechas(consulta, filtro.Desde, filtro.Hasta);

        var totalNoticias = await consulta.CountAsync(cancellationToken);
        var noticias = await consulta
            .OrderByDescending(n => n.IdNoticia)
            .Skip((filtro.Pagina - 1) * filtro.PorPagina)
            .Take(filtro.PorPagina)
            .ToListAsync(cancellationToken);

        return new PaginaResponse<NoticiaListadoResponse>
        {
            Items = noticias.Select(MapperService.ToListadoNoticiaResponse).ToList(),
            Total = totalNoticias,
            Pagina = filtro.Pagina,
            PorPagina = filtro.PorPagina,
            TotalPaginas = CalcularTotalPaginas(totalNoticias, filtro.PorPagina)
        };
    }

    /// <summary>
    /// Cuenta las noticias por estado para las tarjetas del panel. Las desactivadas se cuentan aparte.
    /// </summary>
    /// <param name="cancellationToken">Permite cancelar la operación si la petición se aborta</param>
    /// <returns>Totales por estado</returns>
    public async Task<NoticiaResumenResponse> ObtenerResumenAsync(CancellationToken cancellationToken = default)
    {
        var porEstado = await db.Noticias
            .AsNoTracking()
            .Where(n => n.Activo)
            .GroupBy(n => n.IdEstadoNoticia)
            .Select(g => new { IdEstado = g.Key, Total = g.Count() })
            .ToListAsync(cancellationToken);

        var desactivadas = await db.Noticias
            .AsNoTracking()
            .CountAsync(n => !n.Activo, cancellationToken);

        int Contar(int idEstado) => porEstado.FirstOrDefault(x => x.IdEstado == idEstado)?.Total ?? 0;

        return new NoticiaResumenResponse
        {
            Borradores = Contar(EstadoNoticiaId.Borrador),
            Programadas = Contar(EstadoNoticiaId.Programada),
            Publicadas = Contar(EstadoNoticiaId.Publicada),
            Archivadas = Contar(EstadoNoticiaId.Archivada),
            Desactivadas = desactivadas
        };
    }

    /// <summary>
    /// Obtiene el detalle de una noticia en cualquier estado, para uso administrativo.
    /// </summary>
    /// <param name="id">ID de la noticia</param>
    /// <param name="cancellationToken">Permite cancelar la operación si la petición se aborta</param>
    /// <returns>La noticia, o null si no existe</returns>
    public async Task<NoticiaResponse?> ObtenerAsync(int id, CancellationToken cancellationToken = default)
    {
        var noticia = await ConsultaBase()
            .SingleOrDefaultAsync(n => n.IdNoticia == id, cancellationToken);

        return noticia is null ? null : ADetalle(noticia, noticia.CategoriaNoticia.Nombre);
    }

    /// <summary>
    /// Valida y crea una noticia, y deja el registro en la bitácora dentro de la misma transacción.
    /// </summary>
    /// <param name="request">Datos de la noticia</param>
    /// <param name="idUsuario">ID del usuario que la crea</param>
    /// <param name="cancellationToken">Permite cancelar la operación si la petición se aborta</param>
    /// <returns>La noticia creada o los errores de validación</returns>
    public async Task<ResultadoNoticia> CrearAsync(
        NoticiaRequest request, int idUsuario, CancellationToken cancellationToken = default)
    {
        var ahora = DateTime.UtcNow;
        var categorias = await db.CategoriasNoticia.AsNoTracking().ToListAsync(cancellationToken);

        var (datos, errores) = Validar(request, ahora, esCreacion: true, categorias);
        if (datos is null)
        {
            return ResultadoNoticia.ConErrores(errores);
        }

        var noticia = new Noticia
        {
            Titulo = datos.Titulo,
            Cuerpo = datos.Cuerpo,
            IdCategoriaNoticia = datos.IdCategoria,
            IdEstadoNoticia = datos.IdEstado,
            FechaPublicacion = ResolverFechaPublicacion(datos, null, ahora),
            RutaImagenDestacada = datos.RutaImagen,
            Activo = true,
            FechaCreacion = ahora
        };

        // Se necesita el Id generado para la bitácora, así que se guarda en dos pasos dentro de
        // una misma transacción: si falla el registro de auditoría, la noticia tampoco queda.
        await using var transaccion = await db.Database.BeginTransactionAsync(cancellationToken);
        db.Noticias.Add(noticia);
        await db.SaveChangesAsync(cancellationToken);

        RegistrarAuditoria(idUsuario, $"Creó la noticia {noticia.IdNoticia}", ahora);
        await db.SaveChangesAsync(cancellationToken);
        await transaccion.CommitAsync(cancellationToken);

        return ResultadoNoticia.Ok(ADetalle(noticia, datos.NombreCategoria));
    }

    /// <summary>
    /// Modifica una noticia existente. Las noticias desactivadas no se pueden modificar.
    /// </summary>
    /// <param name="id">ID de la noticia</param>
    /// <param name="request">Datos nuevos</param>
    /// <param name="idUsuario">ID del usuario que la modifica</param>
    /// <param name="cancellationToken">Permite cancelar la operación si la petición se aborta</param>
    /// <returns>El resultado: correcto, no encontrada, desactivada o con errores de validación</returns>
    public async Task<ResultadoNoticia> ActualizarAsync(
        int id, NoticiaRequest request, int idUsuario, CancellationToken cancellationToken = default)
    {
        var noticia = await db.Noticias.SingleOrDefaultAsync(n => n.IdNoticia == id, cancellationToken);
        if (noticia is null)
        {
            return ResultadoNoticia.NoExiste();
        }

        if (!noticia.Activo)
        {
            return ResultadoNoticia.EstaDesactivada();
        }

        var ahora = DateTime.UtcNow;
        var categorias = await db.CategoriasNoticia.AsNoTracking().ToListAsync(cancellationToken);

        var (datos, errores) = Validar(request, ahora, esCreacion: false, categorias);
        if (datos is null)
        {
            return ResultadoNoticia.ConErrores(errores);
        }

        // La fecha se calcula antes de asignar los campos: depende del valor anterior de la noticia.
        var fechaPublicacion = ResolverFechaPublicacion(datos, noticia, ahora);

        noticia.Titulo = datos.Titulo;
        noticia.Cuerpo = datos.Cuerpo;
        noticia.IdCategoriaNoticia = datos.IdCategoria;
        noticia.IdEstadoNoticia = datos.IdEstado;
        noticia.FechaPublicacion = fechaPublicacion;
        noticia.RutaImagenDestacada = datos.RutaImagen;
        noticia.FechaModificacion = ahora;

        RegistrarAuditoria(idUsuario, $"Modificó la noticia {id}", ahora);
        await db.SaveChangesAsync(cancellationToken);

        return ResultadoNoticia.Ok(ADetalle(noticia, datos.NombreCategoria));
    }

    /// <summary>
    /// Eliminación lógica (Activo = false): la noticia se retira del portal público pero se conserva.
    /// Es idempotente. Devuelve false cuando la noticia no existe.
    /// </summary>
    public async Task<bool> DesactivarAsync(int id, int idUsuario, CancellationToken cancellationToken = default)
    {
        var noticia = await db.Noticias.SingleOrDefaultAsync(n => n.IdNoticia == id, cancellationToken);
        if (noticia is null)
        {
            return false;
        }

        if (!noticia.Activo)
        {
            return true;
        }

        var ahora = DateTime.UtcNow;
        noticia.Activo = false;
        noticia.FechaModificacion = ahora;
        RegistrarAuditoria(idUsuario, $"Desactivó la noticia {id}", ahora);
        await db.SaveChangesAsync(cancellationToken);

        return true;
    }

    /* ---------- Portal público (RF-SN-01.01.06) ---------- */

    /// <summary>
    /// Lista las noticias del portal público (RF-SN-01.01.06), ordenadas por fecha de publicación.
    /// </summary>
    /// <param name="filtro">Término, categoría, rango de fechas y paginación</param>
    /// <param name="cancellationToken">Permite cancelar la operación si la petición se aborta</param>
    /// <returns>La página de noticias visibles</returns>
    public async Task<PaginaResponse<NoticiaPublicaListadoResponse>> ListarPublicasAsync(
        NoticiaPublicaFiltroRequest filtro, CancellationToken cancellationToken = default)
    {
        var consulta = AplicarBusqueda(ConsultaPublica(DateTime.UtcNow), filtro.Termino);

        if (!string.IsNullOrWhiteSpace(filtro.Categoria))
        {
            var categoria = filtro.Categoria.Trim();
            consulta = consulta.Where(n => n.CategoriaNoticia.Nombre == categoria);
        }

        consulta = AplicarRangoDeFechas(consulta, filtro.Desde, filtro.Hasta);

        var total = await consulta.CountAsync(cancellationToken);
        var noticias = await consulta
            .OrderByDescending(n => n.FechaPublicacion)
            .ThenByDescending(n => n.IdNoticia)
            .Skip((filtro.Pagina - 1) * filtro.PorPagina)
            .Take(filtro.PorPagina)
            .ToListAsync(cancellationToken);

        return new PaginaResponse<NoticiaPublicaListadoResponse>
        {
            Items = noticias.Select(APublicaListado).ToList(),
            Total = total,
            Pagina = filtro.Pagina,
            PorPagina = filtro.PorPagina,
            TotalPaginas = CalcularTotalPaginas(total, filtro.PorPagina)
        };
    }

    /// <summary>
    /// Obtiene una noticia solo si es visible para el público.
    /// </summary>
    /// <param name="id">ID de la noticia</param>
    /// <param name="cancellationToken">Permite cancelar la operación si la petición se aborta</param>
    /// <returns>La noticia, o null si no existe o todavía no es pública</returns>
    public async Task<NoticiaPublicaResponse?> ObtenerPublicaAsync(int id, CancellationToken cancellationToken = default)
    {
        var noticia = await ConsultaPublica(DateTime.UtcNow)
            .SingleOrDefaultAsync(n => n.IdNoticia == id, cancellationToken);

        if (noticia is null || noticia.FechaPublicacion is null)
        {
            return null;
        }

        return new NoticiaPublicaResponse
        {
            IdNoticia = noticia.IdNoticia,
            Titulo = noticia.Titulo,
            Cuerpo = noticia.Cuerpo,
            Categoria = noticia.CategoriaNoticia.Nombre,
            FechaPublicacion = noticia.FechaPublicacion.Value,
            RutaImagenDestacada = noticia.RutaImagenDestacada
        };
    }

    
    /// <summary>
    /// Nos da una consulta a la bse de datos de las noticias con sus respecitvas categorias
    /// </summary>
    /// <returns>Objeto IQueryable que obtiene las noticias y sus categorias</returns>
    private IQueryable<Noticia> ConsultaBase() =>
        db.Noticias.AsNoTracking().Include(n => n.CategoriaNoticia);

    /// <summary>
    /// Regla del portal público: solo noticias activas, en estado Publicada y con fecha ya cumplida.
    /// </summary>
    /// <param name="ahora">Momento contra el que se compara la fecha de publicación (UTC)</param>
    private IQueryable<Noticia> ConsultaPublica(DateTime ahora) =>
        ConsultaBase()
            .Where(n => n.Activo && n.IdEstadoNoticia == EstadoNoticiaId.Publicada && n.FechaPublicacion <= ahora);

    /// <summary>
    /// Nos da una consulta con un filtro like agregado el cual filtra por el titulo y el cuerpo
    /// </summary>
    /// <param name="consulta">La consulta base a la que le queremos agregar el filtro</param>
    /// <param name="termino">Lo que le vamos a agregar a la consulta para que filtre por</param>
    /// <example>
    /// termino = Hola
    /// Entonces busca solamente las noticias que en su titulo o en el cuerpo contengan hola
    /// </example>
    /// <returns></returns>
    private static IQueryable<Noticia> AplicarBusqueda(IQueryable<Noticia> consulta, string? termino)
    {
        if (string.IsNullOrWhiteSpace(termino))
        {
            return consulta;
        }

        var patron = $"%{EscaparLike(termino.Trim())}%"; // Los signos de porcentaje es para que el filtro se por "contiene"
        return consulta.Where(n =>
            EF.Functions.ILike(n.Titulo, patron, "\\") || EF.Functions.ILike(n.Cuerpo, patron, "\\"));
    }

    /// <summary>
    /// Le aplica a una consulta dada un rango de fecha, para que solo traiga noticias de ese rango especifico
    /// </summary>
    /// <param name="consulta"></param>
    /// <param name="desde">El dia en donde comienza el rango de fecha que se desea aplicar</param>
    /// <param name="hasta">El dia hasta donde termina el rango de fecha que se desea aplicar</param>
    /// <returns>Consulta con el rango de fecha aplicado</returns>
    private static IQueryable<Noticia> AplicarRangoDeFechas(
        IQueryable<Noticia> consulta, DateOnly? desde, DateOnly? hasta)
    {

        // Aplica el rango de fecha desde el inicio del dia
        if (desde is { } fechaDesde)
        {
            var inicio = InicioDelDiaUtc(fechaDesde);
            consulta = consulta.Where(n => n.FechaPublicacion >= inicio);
        }

        if (hasta is { } fechaHasta)
        {
            // "Hasta" incluye todo ese día: se compara contra el inicio del día siguiente.
            var finExclusivo = fechaHasta.Year >= 9999
                ? DateTime.SpecifyKind(DateTime.MaxValue, DateTimeKind.Utc)
                : InicioDelDiaUtc(fechaHasta.AddDays(1));
            consulta = consulta.Where(n => n.FechaPublicacion < finExclusivo);
        }

        return consulta;
    }

    /// <summary>
    /// Obtiene el inicio de un dia dado en formato UTC
    /// </summary>
    /// <param name="dia">El dia al que se le quiere obtener el inicio</param>
    /// <returns>Objeto DateTime con formato UTC con el inicio del dia</returns>
    private static DateTime InicioDelDiaUtc(DateOnly dia)
    {
        if (dia.Year >= 9999)
        {
            return DateTime.SpecifyKind(DateTime.MaxValue, DateTimeKind.Utc);
        }

        var local = dia.ToDateTime(TimeOnly.MinValue);
        return DateTime.SpecifyKind(local - FormateadorFecha.DesfaseCostaRica, DateTimeKind.Utc);
    }

    /// <summary>
    /// Le pone barra invertidas delante a caracteres especiales para que la base de datos entienda que son texto no comodines, a esto se le conoce como escapar.
    /// </summary>
    /// <param name="texto">El texto que queremos escapar</param>
    /// <returns>El string escapado, o sea con barra invertidas antes de caracteres especiales para que se interpreten como texto</returns>
    /// <example>
    /// Entrada:   100%_oferta
    /// Salida:    100\%\_oferta
    /// Patrón:    %100\%\_oferta%
    /// </example>
    private static string EscaparLike(string texto) =>
        texto.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");

    /// <summary>
    /// Calcula el total de las paginas
    /// </summary>
    /// <param name="total">Total de items que se mostraran en la pagina</param>
    /// <param name="porPagina">Cuatos items se muestran por pagina</param>
    /// <returns>Un entero que obtenemos de la divicion entre el total de pagina y la cantidad que se muestra en cada una</returns>
    private static int CalcularTotalPaginas(int total, int porPagina) =>
        Math.Max(1, (int)Math.Ceiling(total / (double)porPagina));

    /* ---------- Validación y reglas ---------- */

    /// <summary>
    /// Datos de una solicitud que ya pasaron la validación.
    /// </summary>
    private sealed record DatosValidados(
        string Titulo,
        string Cuerpo,
        int IdCategoria,
        string NombreCategoria,
        int IdEstado,
        DateTime? FechaProgramada,
        string? RutaImagen);

    /// <summary>
    /// Aplica las mismas reglas que validarNoticia() del frontend (frontend/src/lib/noticias.ts).
    /// </summary>
    /// <param name="request">Datos recibidos</param>
    /// <param name="ahora">Momento actual en UTC</param>
    /// <param name="esCreacion">Indica si es una noticia nueva, que no puede nacer Archivada</param>
    /// <param name="categorias">Catálogo de categorías</param>
    /// <returns>Los datos normalizados, o null junto con los errores por campo</returns>
    private static (DatosValidados? Datos, Dictionary<string, string[]> Errores) Validar(
        NoticiaRequest request, DateTime ahora, bool esCreacion, IReadOnlyList<CategoriaNoticia> categorias)
    {
        var errores = new Dictionary<string, string[]>();

        var titulo = request.Titulo.Trim();
        if (titulo.Length < TituloMin || titulo.Length > TituloMax)
        {
            errores["titulo"] = [$"El título debe tener entre {TituloMin} y {TituloMax} caracteres."];
        }

        var cuerpo = request.Cuerpo.Trim();
        if (cuerpo.Length < CuerpoMin)
        {
            errores["cuerpo"] = [$"El contenido debe tener al menos {CuerpoMin} caracteres."];
        }

        var categoriaSolicitada = request.Categoria.Trim();
        var categoria = categorias.FirstOrDefault(
            c => string.Equals(c.Nombre, categoriaSolicitada, StringComparison.OrdinalIgnoreCase));
        if (categoria is null)
        {
            errores["categoria"] = [$"La categoría no existe. Use una de: {string.Join(", ", categorias.Select(c => c.Nombre))}."];
        }

        if (!EstadoNoticiaId.TryObtenerId(request.Estado, out var idEstado))
        {
            errores["estado"] = ["El estado debe ser Borrador, Programada, Publicada o Archivada."];
        }
        else if (esCreacion && idEstado == EstadoNoticiaId.Archivada)
        {
            errores["estado"] = ["Una noticia nueva no puede crearse como Archivada."];
        }

        DateTime? fechaProgramada = null;
        if (idEstado == EstadoNoticiaId.Programada)
        {
            if (request.FechaPublicacion is null)
            {
                errores["fechaPublicacion"] = ["Indique la fecha y hora de publicación."];
            }
            else
            {
                fechaProgramada = AUtc(request.FechaPublicacion.Value);
                if (fechaProgramada <= ahora)
                {
                    errores["fechaPublicacion"] = ["La fecha de publicación debe ser futura."];
                }
            }
        }

        var ruta = string.IsNullOrWhiteSpace(request.RutaImagenDestacada)
            ? null
            : request.RutaImagenDestacada.Trim();
        if (ruta is not null && !ImagenService.EsRutaValida(ruta, ImagenService.CarpetaNoticias))
        {
            errores["rutaImagenDestacada"] = ["La imagen no es válida. Súbala primero con POST /api/noticias/imagen."];
        }

        if (errores.Count > 0)
        {
            return (null, errores);
        }

        return (
            new DatosValidados(
                titulo, cuerpo, categoria!.IdCategoriaNoticia, categoria.Nombre, idEstado, fechaProgramada, ruta),
            errores);
    }

    /// <summary>
    /// Define la fecha de publicación según el estado (igual que resolverFechaPublicacion() del frontend):
    /// Borrador no tiene fecha; Programada usa la elegida; Publicada conserva la anterior si ya estaba
    /// cumplida o se publica en este momento; Archivada conserva la que tuviera.
    /// </summary>
    /// <param name="datos">Datos validados</param>
    /// <param name="previa">La noticia antes del cambio, o null si es nueva</param>
    /// <param name="ahora">Momento actual en UTC</param>
    private static DateTime? ResolverFechaPublicacion(DatosValidados datos, Noticia? previa, DateTime ahora)
    {
        switch (datos.IdEstado)
        {
            case EstadoNoticiaId.Programada:
                return datos.FechaProgramada;

            case EstadoNoticiaId.Publicada:
                var anterior = previa?.FechaPublicacion;
                return anterior is { } fecha && fecha <= ahora ? fecha : ahora;

            case EstadoNoticiaId.Archivada:
                return previa?.FechaPublicacion;

            default:
                return null;
        }
    }

    /// <summary>
    /// Convierte la fecha a UTC, porque Npgsql solo acepta fechas UTC en columnas timestamptz.
    /// </summary>
    private static DateTime AUtc(DateTime fecha) =>
        fecha.Kind == DateTimeKind.Utc ? fecha : fecha.ToUniversalTime();

    /// <summary>
    /// Agrega un registro a la bitácora. No guarda: lo hace el método que lo llama.
    /// </summary>
    private void RegistrarAuditoria(int idUsuario, string accion, DateTime fecha) =>
        db.RegistrosAuditoria.Add(new RegistroAuditoria
        {
            IdUsuario = idUsuario,
            Modulo = Modulo,
            Accion = accion,
            Fecha = fecha
        });


    /// <summary>
    /// Convierte una noticia al DTO de detalle.
    /// </summary>
    private static NoticiaResponse ADetalle(Noticia noticia, string nombreCategoria) => new()
    {
        IdNoticia = noticia.IdNoticia,
        Titulo = noticia.Titulo,
        Cuerpo = noticia.Cuerpo,
        Categoria = nombreCategoria,
        Estado = EstadoNoticiaId.Nombre(noticia.IdEstadoNoticia),
        FechaPublicacion = noticia.FechaPublicacion,
        RutaImagenDestacada = noticia.RutaImagenDestacada,
        Activo = noticia.Activo,
        FechaCreacion = noticia.FechaCreacion,
        FechaModificacion = noticia.FechaModificacion
    };

    /// <summary>
    /// Convierte una noticia publicada al DTO del listado público.
    /// </summary>
    private static NoticiaPublicaListadoResponse APublicaListado(Noticia noticia) => new()
    {
        IdNoticia = noticia.IdNoticia,
        Titulo = noticia.Titulo,
        Extracto = noticia.ObtenerExtractoDelCuerpo(),
        Categoria = noticia.CategoriaNoticia.Nombre,
        FechaPublicacion = noticia.FechaPublicacion!.Value,
        RutaImagenDestacada = noticia.RutaImagenDestacada
    };
}
