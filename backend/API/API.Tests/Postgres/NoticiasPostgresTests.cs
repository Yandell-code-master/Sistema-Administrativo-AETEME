using API.Dtos;
using API.Models;
using API.Services;
using API.Tests.Infraestructura;
using Microsoft.EntityFrameworkCore;

namespace API.Tests.Postgres;

/// <summary>
/// Consultas de noticias contra PostgreSQL real: búsqueda con ILIKE, agrupaciones, filtros por estado y fechas,
/// y la regla de visibilidad del portal público. Esas consultas se traducen a SQL, algo que la base en memoria no valida.
/// </summary>
public sealed class NoticiasPostgresTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>
{
    [FactPostgres]
    public async Task ListarCategorias_DevuelveLasDelCatalogoEnOrdenAlfabetico()
    {
        var prefijo = Prefijo();
        await GuardarCategoriaAsync($"{prefijo}-B");
        await GuardarCategoriaAsync($"{prefijo}-A");

        await using var db = postgres.CrearContexto();
        var categorias = await new NoticiaService(db).ListarCategoriasAsync();

        var propias = categorias.Where(c => c.StartsWith(prefijo)).ToList();
        Assert.Equal(new[] { $"{prefijo}-A", $"{prefijo}-B" }, propias.ToArray());
    }

    [FactPostgres]
    public async Task Listar_BuscaPorTitulo_SinDistinguirMayusculas()
    {
        var prefijo = Prefijo();
        var categoria = await GuardarCategoriaAsync($"{prefijo}-cat");
        await GuardarNoticiaAsync(categoria, $"{prefijo} Torneo Nacional", EstadoNoticiaId.Publicada, DateTime.UtcNow.AddDays(-1));
        await GuardarNoticiaAsync(categoria, $"{prefijo} Entrenamiento", EstadoNoticiaId.Publicada, DateTime.UtcNow.AddDays(-1));

        await using var db = postgres.CrearContexto();
        var pagina = await new NoticiaService(db).ListarAsync(
            new NoticiaFiltroRequest { Termino = $"{prefijo.ToUpperInvariant()} torneo" });

        Assert.Equal(1, pagina.Total);
        Assert.Contains("Torneo", pagina.Items.Single().Titulo);
    }

    [FactPostgres]
    public async Task Listar_BusquedaConPorcentaje_NoActuaComoComodin()
    {
        var prefijo = Prefijo();
        var categoria = await GuardarCategoriaAsync($"{prefijo}-cat");
        await GuardarNoticiaAsync(categoria, $"{prefijo} Oferta 100% real", EstadoNoticiaId.Publicada, DateTime.UtcNow.AddDays(-1));
        await GuardarNoticiaAsync(categoria, $"{prefijo} Oferta 1000 real", EstadoNoticiaId.Publicada, DateTime.UtcNow.AddDays(-1));

        await using var db = postgres.CrearContexto();
        var pagina = await new NoticiaService(db).ListarAsync(
            new NoticiaFiltroRequest { Termino = "100%" });

        Assert.Single(pagina.Items.Where(n => n.Titulo.StartsWith(prefijo)));
    }

    [FactPostgres]
    public async Task Listar_FiltraPorEstado_Y_PorDesactivadas()
    {
        var prefijo = Prefijo();
        var categoria = await GuardarCategoriaAsync($"{prefijo}-cat");
        await GuardarNoticiaAsync(categoria, $"{prefijo} borrador", EstadoNoticiaId.Borrador, null);
        await GuardarNoticiaAsync(categoria, $"{prefijo} publicada", EstadoNoticiaId.Publicada, DateTime.UtcNow.AddDays(-1));
        await GuardarNoticiaAsync(categoria, $"{prefijo} apagada", EstadoNoticiaId.Publicada, DateTime.UtcNow.AddDays(-1), activo: false);

        await using var db = postgres.CrearContexto();
        var servicio = new NoticiaService(db);

        var publicadas = await servicio.ListarAsync(new NoticiaFiltroRequest { Termino = prefijo, Estado = "Publicada" });
        var desactivadas = await servicio.ListarAsync(new NoticiaFiltroRequest { Termino = prefijo, Estado = "Desactivada" });

        Assert.Equal(new[] { $"{prefijo} publicada" }, publicadas.Items.Select(n => n.Titulo).ToArray());
        Assert.Equal(new[] { $"{prefijo} apagada" }, desactivadas.Items.Select(n => n.Titulo).ToArray());
    }

    [FactPostgres]
    public async Task Listar_FiltraPorRangoDeFechas()
    {
        var prefijo = Prefijo();
        var categoria = await GuardarCategoriaAsync($"{prefijo}-cat");
        var hoy = DateTime.UtcNow;
        await GuardarNoticiaAsync(categoria, $"{prefijo} vieja", EstadoNoticiaId.Publicada, hoy.AddDays(-30));
        await GuardarNoticiaAsync(categoria, $"{prefijo} reciente", EstadoNoticiaId.Publicada, hoy.AddDays(-2));

        await using var db = postgres.CrearContexto();
        var pagina = await new NoticiaService(db).ListarAsync(new NoticiaFiltroRequest
        {
            Termino = prefijo,
            Desde = DateOnly.FromDateTime(hoy.AddDays(-5)),
            Hasta = DateOnly.FromDateTime(hoy)
        });

        Assert.Equal(new[] { $"{prefijo} reciente" }, pagina.Items.Select(n => n.Titulo).ToArray());
    }

    [FactPostgres]
    public async Task ObtenerResumen_CuentaPorEstado_Y_AparteLasDesactivadas()
    {
        var categoria = await GuardarCategoriaAsync($"{Prefijo()}-cat");

        // Los totales son globales para la base compartida: se compara contra el valor de antes.
        NoticiaResumenResponse inicial;
        await using (var antes = postgres.CrearContexto())
        {
            inicial = await new NoticiaService(antes).ObtenerResumenAsync();
        }

        await GuardarNoticiaAsync(categoria, "Resumen borrador", EstadoNoticiaId.Borrador, null);
        await GuardarNoticiaAsync(categoria, "Resumen publicada", EstadoNoticiaId.Publicada, DateTime.UtcNow.AddDays(-1));
        await GuardarNoticiaAsync(categoria, "Resumen apagada", EstadoNoticiaId.Publicada, DateTime.UtcNow.AddDays(-1), activo: false);

        await using var despues = postgres.CrearContexto();
        var actual = await new NoticiaService(despues).ObtenerResumenAsync();

        Assert.Equal(inicial.Borradores + 1, actual.Borradores);
        Assert.Equal(inicial.Publicadas + 1, actual.Publicadas);
        Assert.Equal(inicial.Desactivadas + 1, actual.Desactivadas);
    }

    [FactPostgres]
    public async Task ListarPublicas_SoloMuestraActivasPublicadasYConFechaCumplida()
    {
        var prefijo = Prefijo();
        var categoria = await GuardarCategoriaAsync($"{prefijo}-cat");
        var visible = await GuardarNoticiaAsync(categoria, $"{prefijo} visible", EstadoNoticiaId.Publicada, DateTime.UtcNow.AddHours(-1));
        await GuardarNoticiaAsync(categoria, $"{prefijo} borrador", EstadoNoticiaId.Borrador, null);
        await GuardarNoticiaAsync(categoria, $"{prefijo} programada", EstadoNoticiaId.Programada, DateTime.UtcNow.AddDays(3));
        await GuardarNoticiaAsync(categoria, $"{prefijo} archivada", EstadoNoticiaId.Archivada, DateTime.UtcNow.AddDays(-1));
        await GuardarNoticiaAsync(categoria, $"{prefijo} desactivada", EstadoNoticiaId.Publicada, DateTime.UtcNow.AddDays(-1), activo: false);

        await using var db = postgres.CrearContexto();
        var servicio = new NoticiaService(db);

        var pagina = await servicio.ListarPublicasAsync(new NoticiaPublicaFiltroRequest { Termino = prefijo });
        Assert.Equal(new[] { $"{prefijo} visible" }, pagina.Items.Select(n => n.Titulo).ToArray());

        Assert.NotNull(await servicio.ObtenerPublicaAsync(visible));
    }

    [FactPostgres]
    public async Task ObtenerPublica_NoticiaProgramada_NoEsVisible()
    {
        var categoria = await GuardarCategoriaAsync($"{Prefijo()}-cat");
        var idProgramada = await GuardarNoticiaAsync(categoria, "Aún no publicada", EstadoNoticiaId.Programada, DateTime.UtcNow.AddDays(2));

        await using var db = postgres.CrearContexto();
        Assert.Null(await new NoticiaService(db).ObtenerPublicaAsync(idProgramada));
    }

    private static string Prefijo()
    {
        var id = Guid.NewGuid().ToString("N");
        return "t" + id.Substring(0, 11);
    }

    private async Task<int> GuardarCategoriaAsync(string nombre)
    {
        await using var db = postgres.CrearContexto();
        var categoria = new CategoriaNoticia { Nombre = nombre };
        db.CategoriasNoticia.Add(categoria);
        await db.SaveChangesAsync();
        return categoria.IdCategoriaNoticia;
    }

    private async Task<int> GuardarNoticiaAsync(
        int idCategoria, string titulo, int idEstado, DateTime? fechaPublicacion, bool activo = true)
    {
        await using var db = postgres.CrearContexto();
        var noticia = new Noticia
        {
            IdCategoriaNoticia = idCategoria,
            IdEstadoNoticia = idEstado,
            Titulo = titulo,
            Cuerpo = "Cuerpo de prueba con suficiente texto para la noticia.",
            FechaPublicacion = fechaPublicacion,
            Activo = activo,
            FechaCreacion = DateTime.UtcNow
        };
        db.Noticias.Add(noticia);
        await db.SaveChangesAsync();
        return noticia.IdNoticia;
    }
}
