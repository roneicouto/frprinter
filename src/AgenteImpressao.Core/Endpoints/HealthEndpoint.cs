using AgenteImpressao.Core.Printing;

namespace AgenteImpressao.Core.Endpoints;

public sealed record HealthResponse(string Status, string Versao, string? ImpressoraPadrao);

public sealed class HealthEndpoint(IImpressoraPadraoProvider impressoras, string versao)
{
    public HealthResponse Handle() =>
        new("ok", versao, impressoras.ObterNomeImpressoraPadrao());
}
