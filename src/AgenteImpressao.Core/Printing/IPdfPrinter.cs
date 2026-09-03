namespace AgenteImpressao.Core.Printing;

public sealed record ResultadoImpressao(bool Sucesso, string? Mensagem)
{
    public static ResultadoImpressao Ok() => new(true, null);
    public static ResultadoImpressao Falha(string mensagem) => new(false, mensagem);
}

/// <summary>
/// Abstrai o envio do PDF para a impressora. A implementação real (Windows,
/// via subprocesso SumatraPDF.exe) vive no projeto AgenteImpressao (WinExe).
/// </summary>
public interface IPdfPrinter
{
    Task<ResultadoImpressao> ImprimirAsync(byte[] pdfBytes, string nomeImpressora, CancellationToken ct);
}
