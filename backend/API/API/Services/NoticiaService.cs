using System.Text.RegularExpressions;
using API.Data;
using API.Dtos;
using API.Models;
using API.Util;
using Microsoft.EntityFrameworkCore;

namespace API.Services;

public enum TipoResultadoNoticia
{
    Ok,
    Invalida,
    NoEncontrada,
    Desactivada
}

/// <summary>Resultado de crear o modificar una noticia; el controller lo traduce a una respuesta HTTP.</summary>
public sealed class ResultadoNoticia
{
    public required TipoResultadoNoticia Tipo { get; init; }
    public NoticiaResponse? Noticia { get; init; }
    public Dictionary<string, string[]>? Errores { get; init; }

    public static ResultadoNoticia Ok(NoticiaResponse noticia) =>
        new() { Tipo = TipoResultadoNoticia.Ok, Noticia = noticia };

    public static ResultadoNoticia ConErrores(Dictionary<string, string[]> errores) =>
        new() { Tipo = TipoResultadoNoticia.Invalida, Errores = errores };

    public static ResultadoNoticia NoExiste() => new() { Tipo = TipoResultadoNoticia.NoEncontrada };

    public static ResultadoNoticia EstaDesactivada() => new() { Tipo = TipoResultadoNoticia.Desactivada };
}

/// <summary>
/// Reglas de negocio del Subsistema de Noticias (RF-SN-01.01): consulta con filtros y paginación,
/// creación, modificación y desactivación lógica, y la vista pública. Cada cambio deja su registro
/// en la bitácora de auditoría dentro de la misma transacción que la operación.
/// </summary>
public sealed class NoticiaService(AetemeDbContext db)
{
    public const string Modulo = "Noticias";

    private const int TituloMin = 5;
    private const int TituloMax = 200;
    private const int CuerpoMin = 20;
    private const int ExtractoMax = 120;

    // Costa Rica no tiene horario de verano: es UTC-6 todo el año. Se usa para interpretar los
    // filtros por fecha (AAAA-MM-DD) como días de Costa Rica y no como días UTC.
    private static readonly TimeSpan DesfaseCostaRica = TimeSpan.FromHours(-6);

    private static readonly Regex Espacios = new(@"\s+", RegexOptions.Compiled | RegexOptions.CultureInvariant);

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

    /* ---------- Administración ---------- */

    public async Task<PaginaResponse<NoticiaListadoResponse>> ListarAsync(
        NoticiaFiltroRequest filtro, CancellationToken cancellationToken = default)
    {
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

        var total = await consulta.CountAsync(cancellationToken);
        var noticias = await consulta
            .OrderByDescending(n => n.IdNoticia)
            .Skip((filtro.Pagina - 1) * filtro.PorPagina)
            .Take(filtro.PorPagina)
            .ToListAsync(cancellationToken);

        return new PaginaResponse<NoticiaListadoResponse>
        {
            Items = noticias.Select(AListado).ToList(),
            Total = total,
            Pagina = filtro.Pagina,
            PorPagina = filtro.PorPagina,
            TotalPaginas = CalcularTotalPaginas(total, filtro.PorPagina)
        };
    }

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

    public async Task<NoticiaResponse?> ObtenerAsync(int id, CancellationToken cancellationToken = default)
    {
        var noticia = await ConsultaBase()
            .SingleOrDefaultAsync(n => n.IdNoticia == id, cancellationToken);

        return noticia is null ? null : ADetalle(noticia, noticia.CategoriaNoticia.Nombre);
    }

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

    /* ---------- Consultas ---------- */

    // Lectura sin seguimiento y con la categoría cargada (se necesita su nombre en todas las respuestas).
    private IQueryable<Noticia> ConsultaBase() =>
        db.Noticias.AsNoTracking().Include(n => n.CategoriaNoticia);

    // Regla del portal público: solo noticias activas, en estado Publicada y con fecha ya cumplida.
    private IQueryable<Noticia> ConsultaPublica(DateTime ahora) =>
        ConsultaBase()
            .Where(n => n.Activo && n.IdEstadoNoticia == EstadoNoticiaId.Publicada && n.FechaPublicacion <= ahora);

    private static IQueryable<Noticia> AplicarBusqueda(IQueryable<Noticia> consulta, string? termino)
    {
        if (string.IsNullOrWhiteSpace(termino))
        {
            return consulta;
        }

        var patron = $"%{EscaparLike(termino.Trim())}%";
        return consulta.Where(n =>
            EF.Functions.ILike(n.Titulo, patron, "\\") || EF.Functions.ILike(n.Cuerpo, patron, "\\"));
    }

    private static IQueryable<Noticia> AplicarRangoDeFechas(
        IQueryable<Noticia> consulta, DateOnly? desde, DateOnly? hasta)
    {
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

    // Medianoche (hora de Costa Rica) de ese día, expresada en UTC.
    private static DateTime InicioDelDiaUtc(DateOnly dia)
    {
        if (dia.Year >= 9999)
        {
            return DateTime.SpecifyKind(DateTime.MaxValue, DateTimeKind.Utc);
        }

        var local = dia.ToDateTime(TimeOnly.MinValue);
        return DateTime.SpecifyKind(local - DesfaseCostaRica, DateTimeKind.Utc);
    }

    // Escapa los comodines de LIKE para que el texto buscado se tome literalmente.
    private static string EscaparLike(string texto) =>
        texto.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");

    private static int CalcularTotalPaginas(int total, int porPagina) =>
        Math.Max(1, (int)Math.Ceiling(total / (double)porPagina));

    /* ---------- Validación y reglas ---------- */

    private sealed record DatosValidados(
        string Titulo,
        string Cuerpo,
        int IdCategoria,
        string NombreCategoria,
        int IdEstado,
        DateTime? FechaProgramada,
        string? RutaImagen);

    // Mismas reglas que validarNoticia() del frontend (frontend/src/lib/noticias.ts).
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

    /* Fecha de publicación según el estado (igual que resolverFechaPublicacion() del frontend):
       Borrador no tiene fecha; Programada usa la fecha elegida; Publicada conserva su fecha anterior
       si ya estaba cumplida o, si no, se publica en este momento; Archivada conserva la que tuviera. */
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

    // Npgsql solo acepta fechas UTC para columnas timestamptz.
    private static DateTime AUtc(DateTime fecha) =>
        fecha.Kind == DateTimeKind.Utc ? fecha : fecha.ToUniversalTime();

    private void RegistrarAuditoria(int idUsuario, string accion, DateTime fecha) =>
        db.RegistrosAuditoria.Add(new RegistroAuditoria
        {
            IdUsuario = idUsuario,
            Modulo = Modulo,
            Accion = accion,
            Fecha = fecha
        });

    /* ---------- Mapeo a DTOs ---------- */

    private static string CrearExtracto(string cuerpo)
    {
        var plano = Espacios.Replace(cuerpo, " ").Trim();
        return plano.Length > ExtractoMax ? $"{plano[..ExtractoMax].TrimEnd()}…" : plano;
    }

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

    private static NoticiaListadoResponse AListado(Noticia noticia) => new()
    {
        IdNoticia = noticia.IdNoticia,
        Titulo = noticia.Titulo,
        Extracto = CrearExtracto(noticia.Cuerpo),
        Categoria = noticia.CategoriaNoticia.Nombre,
        Estado = EstadoNoticiaId.Nombre(noticia.IdEstadoNoticia),
        FechaPublicacion = noticia.FechaPublicacion,
        RutaImagenDestacada = noticia.RutaImagenDestacada,
        Activo = noticia.Activo,
        FechaCreacion = noticia.FechaCreacion,
        FechaModificacion = noticia.FechaModificacion
    };

    private static NoticiaPublicaListadoResponse APublicaListado(Noticia noticia) => new()
    {
        IdNoticia = noticia.IdNoticia,
        Titulo = noticia.Titulo,
        Extracto = CrearExtracto(noticia.Cuerpo),
        Categoria = noticia.CategoriaNoticia.Nombre,
        FechaPublicacion = noticia.FechaPublicacion!.Value,
        RutaImagenDestacada = noticia.RutaImagenDestacada
    };
}
