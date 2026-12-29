using AgenteImpressao.Core.Configuration;
using Xunit;

namespace AgenteImpressao.Core.Tests;

public class EscalaCupomTests : IDisposable
{
    private readonly string _arquivo = Path.Combine(Path.GetTempPath(), $"escala-{Guid.NewGuid()}.txt");

    public void Dispose() => File.Delete(_arquivo);

    [Fact]
    public void SemArquivo_Usa83() => Assert.Equal(83, new EscalaCupom(_arquivo).Ler());

    [Fact]
    public void GravaEDepoisLe()
    {
        new EscalaCupom(_arquivo).Gravar(90);
        Assert.Equal(90, new EscalaCupom(_arquivo).Ler());
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("10")]
    [InlineData("150")]
    public void ValorInvalidoNoArquivo_Usa83(string conteudo)
    {
        File.WriteAllText(_arquivo, conteudo);
        Assert.Equal(83, new EscalaCupom(_arquivo).Ler());
    }
}
