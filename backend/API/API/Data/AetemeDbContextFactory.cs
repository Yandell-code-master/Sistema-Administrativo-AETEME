using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace API.Data;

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
