using API.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace API.Tests.Infraestructura;

/// <summary>
/// Crea una base de datos PostgreSQL temporal, le aplica las migraciones reales del proyecto y la borra al terminar.
/// Se conecta con la cadena de la variable TEST_POSTGRES_CONNECTION (debe poder crear bases de datos).
/// </summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    private string? _cadenaServidor;
    private string? _nombreBaseDeDatos;

    public string? CadenaConexion { get; private set; }

    public async Task InitializeAsync()
    {
        _cadenaServidor = Environment.GetEnvironmentVariable(FactPostgresAttribute.Variable);
        if (string.IsNullOrWhiteSpace(_cadenaServidor))
        {
            return; // Sin PostgreSQL las pruebas se omiten y no hay nada que preparar.
        }

        _nombreBaseDeDatos = $"aeteme_test_{Guid.NewGuid():N}";

        await using (var conexion = new NpgsqlConnection(_cadenaServidor))
        {
            await conexion.OpenAsync();
            await using var comando = new NpgsqlCommand($"CREATE DATABASE \"{_nombreBaseDeDatos}\"", conexion);
            await comando.ExecuteNonQueryAsync();
        }

        CadenaConexion = new NpgsqlConnectionStringBuilder(_cadenaServidor)
        {
            Database = _nombreBaseDeDatos
        }.ConnectionString;

        // Las mismas migraciones que se aplican en desarrollo: si el modelo y las migraciones se desfasan, falla aquí.
        await using var db = CrearContexto();
        await db.Database.MigrateAsync();
    }

    /// <summary>Un contexto nuevo contra la base temporal. Cada prueba crea el suyo y lo libera.</summary>
    public AetemeDbContext CrearContexto()
    {
        var opciones = new DbContextOptionsBuilder<AetemeDbContext>()
            .UseNpgsql(CadenaConexion)
            .Options;
        return new AetemeDbContext(opciones);
    }

    public async Task DisposeAsync()
    {
        if (_nombreBaseDeDatos is null)
        {
            return;
        }

        // Cierra las conexiones en el pool para que PostgreSQL permita borrar la base.
        NpgsqlConnection.ClearAllPools();

        await using var conexion = new NpgsqlConnection(_cadenaServidor);
        await conexion.OpenAsync();
        await using var comando = new NpgsqlCommand(
            $"DROP DATABASE IF EXISTS \"{_nombreBaseDeDatos}\" WITH (FORCE)", conexion);
        await comando.ExecuteNonQueryAsync();
    }
}
