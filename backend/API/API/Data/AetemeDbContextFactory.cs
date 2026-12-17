using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace API.Data;

/// <summary>
/// Permite a las herramientas dotnet-ef crear el contexto sin arrancar la aplicación.
/// Lee la cadena de conexión de la variable ConnectionStrings__DefaultConnection.
/// </summary>
public sealed class AetemeDbContextFactory : IDesignTimeDbContextFactory<AetemeDbContext>
{
    public AetemeDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection");

        var options = new DbContextOptionsBuilder<AetemeDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        return new AetemeDbContext(options);
    }
}
