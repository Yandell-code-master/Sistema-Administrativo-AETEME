using API.Models;
using Microsoft.EntityFrameworkCore;

namespace API.Data;

/// <summary>
/// Datos iniciales del módulo de noticias. Los estados (EstadoNoticia) no se siembran aquí: se cargan
/// con la migración porque el sistema no funciona sin ellos.
/// </summary>
public static class NoticiasSeed
{
    // Categorías sugeridas en el diseño de datos (AETEME debe confirmarlas o ajustarlas).
    private static readonly string[] CategoriasIniciales = ["Torneos", "Comunicados", "Resultados", "Entrenamientos"];

    /// <summary>
    /// Carga las categorías sugeridas solo si el catálogo está vacío. Se usan inserciones normales
    /// (no HasData) para que la secuencia de la columna autogenerada quede al día y las categorías
    /// nuevas que se agreguen después no choquen con los Id sembrados.
    /// </summary>
    public static async Task SembrarCategoriasAsync(
        AetemeDbContext db, ILogger logger, CancellationToken cancellationToken = default)
    {
        if (await db.CategoriasNoticia.AnyAsync(cancellationToken))
        {
            return;
        }

        db.CategoriasNoticia.AddRange(
            CategoriasIniciales.Select(nombre => new CategoriaNoticia { Nombre = nombre }));

        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Categorías de noticias iniciales creadas.");
    }

    /// <summary>
    /// Noticias de ejemplo para desarrollo (equivalen a los datos de prueba del frontend). Solo se
    /// insertan cuando la tabla está vacía y cumplen las reglas del flujo de publicación:
    /// Borrador sin fecha; Programada con fecha futura; Publicada con fecha pasada.
    /// </summary>
    public static async Task SembrarNoticiasDeEjemploAsync(
        AetemeDbContext db, ILogger logger, CancellationToken cancellationToken = default)
    {
        if (await db.Noticias.AnyAsync(cancellationToken))
        {
            return;
        }

        var categorias = await db.CategoriasNoticia
            .ToDictionaryAsync(c => c.Nombre, c => c.IdCategoriaNoticia, cancellationToken);

        if (!CategoriasIniciales.All(categorias.ContainsKey))
        {
            logger.LogWarning("No se crearon noticias de ejemplo: el catálogo de categorías fue modificado.");
            return;
        }

        var ahora = DateTime.UtcNow;
        DateTime Hace(int dias) => ahora.AddDays(-dias);
        DateTime Dentro(int dias) => ahora.AddDays(dias);

        Noticia Nueva(
            string titulo, string cuerpo, string categoria, int idEstado, DateTime? fechaPublicacion,
            DateTime fechaCreacion, DateTime? fechaModificacion = null, bool activo = true) => new()
        {
            Titulo = titulo,
            Cuerpo = cuerpo,
            IdCategoriaNoticia = categorias[categoria],
            IdEstadoNoticia = idEstado,
            FechaPublicacion = fechaPublicacion,
            FechaCreacion = fechaCreacion,
            FechaModificacion = fechaModificacion,
            Activo = activo
        };

        db.Noticias.AddRange(
            Nueva(
                "Inscripciones abiertas al Torneo Interescolar de Tenis de Mesa",
                "Los centros educativos del cantón ya pueden inscribir a sus equipos. El torneo se jugará por categorías y la inscripción se realiza desde el enlace externo indicado en la convocatoria.",
                "Torneos", EstadoNoticiaId.Publicada, Hace(30), Hace(31)),
            Nueva(
                "Balance de la temporada 2025 de la asociación",
                "Repaso de los logros deportivos y administrativos de la temporada: participación en torneos, nuevos convenios con patrocinadores y crecimiento del semillero infantil.",
                "Resultados", EstadoNoticiaId.Archivada, Hace(90), Hace(92), Hace(60)),
            Nueva(
                "Rifa pro-fondos para la delegación regional",
                "La asociación realizará una rifa para recaudar fondos que cubran el transporte y la alimentación de la delegación que viajará al torneo regional.",
                "Comunicados", EstadoNoticiaId.Publicada, Hace(20), Hace(22), Hace(2), activo: false),
            Nueva(
                "Convocatoria abierta para el semillero infantil de iniciación deportiva",
                "Dirigido a niñas y niños entre 7 y 12 años con deseos de aprender los fundamentos del tenis de mesa. No se requiere experiencia previa; el equipo básico lo facilita la asociación.",
                "Comunicados", EstadoNoticiaId.Publicada, Hace(14), Hace(15)),
            Nueva(
                "Esparza asegura 4 plazas para los Juegos Deportivos Nacionales",
                "Las jóvenes promesas de la academia lograron clasificar tras una intensa jornada de competencia. Representarán al cantón en los Juegos Deportivos Nacionales.",
                "Torneos", EstadoNoticiaId.Publicada, Hace(9), Hace(10), Hace(8)),
            Nueva(
                "Resultados del Campeonato Cantonal U-15 y U-19 de Esparza",
                "Concluyó el campeonato cantonal con una amplia participación de jóvenes de todo el cantón. Los campeones de cada categoría clasifican al torneo regional; la tabla completa de posiciones está disponible en TTplayBook.",
                "Resultados", EstadoNoticiaId.Publicada, Hace(3), Hace(6)),
            Nueva(
                "Nuevo horario de entrenamientos en el Gimnasio Multiuso",
                "A partir del próximo mes los entrenamientos de la academia cambiarán de horario para dar espacio a las categorías infantiles. El detalle por grupo se publicará una vez que lo confirme la junta directiva.",
                "Comunicados", EstadoNoticiaId.Borrador, null, Hace(5), Hace(4)),
            Nueva(
                "Clasificatorio Abierto Intercantonal Esparza - Puntarenas",
                "Se abre la convocatoria para el clasificatorio intercantonal en categoría libre masculina y femenina. La competencia se realizará en el Gimnasio Multiuso de Esparza y otorgará cupos al regional del Pacífico.",
                "Torneos", EstadoNoticiaId.Programada, Dentro(6), Hace(4)),
            Nueva(
                "Clínica de servicio y devolución con entrenadores nacionales",
                "Una jornada técnica enfocada en el servicio, la devolución y la preparación física, dirigida a atletas seleccionados de la academia. Los cupos son limitados y se asignarán por orden de inscripción.",
                "Entrenamientos", EstadoNoticiaId.Programada, Dentro(12), Hace(3), Hace(1)),
            Nueva(
                "Taller de arbitraje para nuevos jueces de tenis de mesa",
                "La asociación prepara un taller práctico para formar a los nuevos jueces que atenderán los torneos del cantón. Se revisarán el reglamento vigente, el manejo de la mesa y la forma de resolver los casos más comunes durante un encuentro.",
                "Entrenamientos", EstadoNoticiaId.Borrador, null, Hace(1)));

        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Noticias de ejemplo creadas para el entorno de desarrollo.");
    }
}
