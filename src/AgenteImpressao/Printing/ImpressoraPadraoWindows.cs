using System.Drawing.Printing;
using AgenteImpressao.Core.Printing;

namespace AgenteImpressao.Printing;

public sealed class ImpressoraPadraoWindows : IImpressoraPadraoProvider
{
    public string? ObterNomeImpressoraPadrao()
    {
        var nome = new PrinterSettings().PrinterName;
        return string.IsNullOrWhiteSpace(nome) ? null : nome;
    }
}
