using API.Services;

namespace API.Tests.Services;

public class PasswordPolicyTests
{
    [Theory]
    [InlineData("Admin123!")]
    [InlineData("ClaveSegura1@")]
    [InlineData("Abcdefg1#")]
    [InlineData("ABCDEFG1!")] // sin minúscula, pero la política no la exige
    public void EsValida_ConFormatoCorrecto_DevuelveTrue(string password)
    {
        Assert.True(PasswordPolicy.EsValida(password));
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("abcdefg1!")] // sin mayúscula
    [InlineData("Abcdefgh!")] // sin número
    [InlineData("Abcdefg12")] // sin símbolo
    [InlineData("Ab1!")]      // muy corta
    public void EsValida_ConFormatoIncorrecto_DevuelveFalse(string password)
    {
        Assert.False(PasswordPolicy.EsValida(password));
    }
}
