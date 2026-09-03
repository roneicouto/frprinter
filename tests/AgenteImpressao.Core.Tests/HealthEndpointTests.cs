using AgenteImpressao.Core.Endpoints;
using AgenteImpressao.Core.Printing;
using Xunit;

namespace AgenteImpressao.Core.Tests;

public class HealthEndpointTests
{
    private sealed class ImpressoraFalsa(string? nome) : IImpressoraPadraoProvider
    {
        public string? ObterNomeImpressoraPadrao() => nome;
    }

    [Fact]
    public void Retorna_status_ok_versao_e_impressora_padrao()
    {
        var endpoint = new HealthEndpoint(new ImpressoraFalsa("EPSON TM-T20"), "1.0.0");

        var resposta = endpoint.Handle();

        Assert.Equal("ok", resposta.Status);
        Assert.Equal("1.0.0", resposta.Versao);
        Assert.Equal("EPSON TM-T20", resposta.ImpressoraPadrao);
    }

    [Fact]
    public void Funciona_mesmo_sem_impressora_padrao_configurada()
    {
        var endpoint = new HealthEndpoint(new ImpressoraFalsa(null), "1.0.0");

        var resposta = endpoint.Handle();

        Assert.Equal("ok", resposta.Status);
        Assert.Null(resposta.ImpressoraPadrao);
    }
}
