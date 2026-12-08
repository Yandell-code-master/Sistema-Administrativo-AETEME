using API.Data;
using API.Models;
using Microsoft.EntityFrameworkCore;

namespace API.Services;

/// <summary>
/// Publica automáticamente las noticias Programadas cuando llega su fecha (regla de negocio del
/// Subsistema de Noticias). Revisa cada minuto, así que la publicación puede tardar hasta un minuto
/// después de la hora programada.
/// </summary>
public sealed class PublicacionProgramadaWorker(
    IServiceScopeFactory scopeFactory, ILogger<PublicacionProgramadaWorker> logger) : BackgroundService
{
    private static readonly TimeSpan Intervalo = TimeSpan.FromMinutes(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var temporizador = new PeriodicTimer(Intervalo);

        try
        {
            do
            {
                await PublicarVencidasAsync(stoppingToken);
            }
            while (await temporizador.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException)
        {
            // Apagado normal de la aplicación.
        }
    }

    private async Task PublicarVencidasAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var scope = scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AetemeDbContext>();
            var ahora = DateTime.UtcNow;

            var publicadas = await db.Noticias
                .Where(n => n.Activo && n.IdEstadoNoticia == EstadoNoticiaId.Programada && n.FechaPublicacion <= ahora)
                .ExecuteUpdateAsync(
                    cambios => cambios.SetProperty(n => n.IdEstadoNoticia, EstadoNoticiaId.Publicada),
                    cancellationToken);

            if (publicadas > 0)
            {
                logger.LogInformation("{Cantidad} noticia(s) programada(s) pasaron a Publicada.", publicadas);
            }
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            // Un fallo puntual (por ejemplo, la base aún no responde) no debe detener el servicio.
            logger.LogError(ex, "No se pudo publicar las noticias programadas.");
        }
    }
}
