using System.Reflection;
using API.Controllers;
using Microsoft.AspNetCore.RateLimiting;

namespace API.Tests.Services;

public sealed class AuthControllerRateLimitingTests
{
    [Fact]
    public void ControladorAuth_NoTieneRateLimitDeClase()
    {
        var atributo = typeof(AuthController).GetCustomAttribute<EnableRateLimitingAttribute>();

        Assert.Null(atributo);
    }

    [Fact]
    public void Login_UsaPoliticaAuth()
    {
        var metodo = typeof(AuthController).GetMethod(nameof(AuthController.IniciarSesion));
        var atributo = metodo?.GetCustomAttribute<EnableRateLimitingAttribute>();

        Assert.NotNull(metodo);
        Assert.Equal("auth", atributo?.PolicyName);
    }

    [Fact]
    public void Renovar_UsaPoliticaPropia()
    {
        var metodo = typeof(AuthController).GetMethod(nameof(AuthController.RenovarSesion));
        var atributo = metodo?.GetCustomAttribute<EnableRateLimitingAttribute>();

        Assert.NotNull(metodo);
        Assert.Equal("auth-renovacion", atributo?.PolicyName);
    }

    [Fact]
    public void Yo_NoTieneRateLimit()
    {
        var metodo = typeof(AuthController).GetMethod(nameof(AuthController.ObtenerUsuarioActual));

        Assert.NotNull(metodo);
        Assert.NotNull(metodo.GetCustomAttribute<DisableRateLimitingAttribute>());
        Assert.Null(metodo.GetCustomAttribute<EnableRateLimitingAttribute>());
    }

    [Fact]
    public void CerrarSesion_NoTieneRateLimit()
    {
        var metodo = typeof(AuthController).GetMethod(nameof(AuthController.CerrarSesion));

        Assert.NotNull(metodo);
        Assert.NotNull(metodo.GetCustomAttribute<DisableRateLimitingAttribute>());
        Assert.Null(metodo.GetCustomAttribute<EnableRateLimitingAttribute>());
    }
}
