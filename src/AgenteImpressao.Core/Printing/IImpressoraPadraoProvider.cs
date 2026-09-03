namespace AgenteImpressao.Core.Printing;

/// <summary>
/// Abstrai a leitura da impressora padrão do SO. A implementação real
/// (Windows, via System.Drawing.Printing.PrinterSettings) vive no projeto
/// AgenteImpressao (WinExe) — esta interface existe para o Core continuar
/// testável em qualquer plataforma.
/// </summary>
public interface IImpressoraPadraoProvider
{
    string? ObterNomeImpressoraPadrao();
}
