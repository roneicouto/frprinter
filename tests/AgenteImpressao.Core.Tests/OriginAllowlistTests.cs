using AgenteImpressao.Core.Cors;
using Xunit;

namespace AgenteImpressao.Core.Tests;

public class OriginAllowlistTests
{
    private static readonly string[] PadraoProducao =
    [
        @"^https://[a-z0-9-]+\.frcodelabs\.com\.br$",
        @"^https://[a-z0-9-]+\.frsimpleserp\.com\.br$",
    ];

    [Theory]
    [InlineData("https://alfa.frcodelabs.com.br")]
    [InlineData("https://beta.frcodelabs.com.br")]
    [InlineData("https://qualquer-coisa.frsimpleserp.com.br")]
    public void Permite_subdominio_dos_dominios_de_producao(string origin)
    {
        var allowlist = new OriginAllowlist(PadraoProducao);

        Assert.True(allowlist.IsAllowed(origin));
    }

    [Theory]
    [InlineData("https://evil.com")]
    [InlineData("http://alfa.frcodelabs.com.br")] // sem TLS
    [InlineData("https://alfa.frcodelabs.com.br.evil.com")] // domínio "parecido"
    [InlineData("https://frcodelabs.com.br")] // sem subdomínio
    [InlineData("https://alfa.frcodelabs.com.br:1337")] // porta não faz parte do Origin esperado, mas o valor muda a string inteira
    public void Bloqueia_origem_fora_do_allowlist(string origin)
    {
        var allowlist = new OriginAllowlist(PadraoProducao);

        Assert.False(allowlist.IsAllowed(origin));
    }

    [Fact]
    public void Permite_requisicao_sem_header_Origin__nao_veio_de_navegador_cross_origin()
    {
        var allowlist = new OriginAllowlist(PadraoProducao);

        Assert.True(allowlist.IsAllowed(null));
        Assert.True(allowlist.IsAllowed(string.Empty));
    }

    [Fact]
    public void Allowlist_de_dev_soma_hosts_internos_sem_afetar_producao()
    {
        var padraoDev = PadraoProducao.Concat(
        [
            @"^http://localhost:5173$",
            @"^http://frclabs-sv2:5173$",
        ]);
        var allowlist = new OriginAllowlist(padraoDev);

        Assert.True(allowlist.IsAllowed("http://frclabs-sv2:5173"));
        Assert.True(allowlist.IsAllowed("http://localhost:5173"));
        Assert.True(allowlist.IsAllowed("https://alfa.frcodelabs.com.br"));
        Assert.False(allowlist.IsAllowed("https://evil.com"));
    }
}
