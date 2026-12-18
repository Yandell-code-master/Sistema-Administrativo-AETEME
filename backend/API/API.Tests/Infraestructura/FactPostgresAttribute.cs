namespace API.Tests.Infraestructura;

/// <summary>
/// Marca una prueba que necesita un PostgreSQL real. Si la variable de entorno TEST_POSTGRES_CONNECTION
/// no está definida, la prueba se omite (así `dotnet test` sigue funcionando sin base de datos).
/// En el CI la variable siempre está definida, por lo que estas pruebas sí se ejecutan.
/// </summary>
public sealed class FactPostgresAttribute : FactAttribute
{
    public const string Variable = "TEST_POSTGRES_CONNECTION";

    public FactPostgresAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(Variable)))
        {
            Skip = $"Define la variable {Variable} para ejecutar esta prueba contra PostgreSQL real.";
        }
    }
}
