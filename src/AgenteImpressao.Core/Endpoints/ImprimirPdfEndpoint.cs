using AgenteImpressao.Core.Printing;

namespace AgenteImpressao.Core.Endpoints;

public sealed class ImprimirPdfResultado
{
    public int StatusCode { get; }
    public bool Sucesso { get; }
    public string? Mensagem { get; }

    private ImprimirPdfResultado(int statusCode, bool sucesso, string? mensagem)
    {
        StatusCode = statusCode;
        Sucesso = sucesso;
        Mensagem = mensagem;
    }

    public static ImprimirPdfResultado Ok() => new(200, true, null);
    public static ImprimirPdfResultado Erro(int statusCode, string mensagem) => new(statusCode, false, mensagem);
}

public sealed class ImprimirPdfEndpoint(IImpressoraPadraoProvider impressoras, IPdfPrinter printer)
{
    public async Task<ImprimirPdfResultado> HandleAsync(byte[]? corpo, string? contentType, CancellationToken ct)
    {
        if (corpo is null || corpo.Length == 0)
        {
            return ImprimirPdfResultado.Erro(400, "Corpo vazio");
        }

        // Content-Type pode vir com parâmetros (ex.: "application/pdf; charset=binary") —
        // só o tipo base importa.
        var tipoBase = contentType?.Split(';')[0].Trim();
        if (!string.Equals(tipoBase, "application/pdf", StringComparison.OrdinalIgnoreCase))
        {
            return ImprimirPdfResultado.Erro(400, "Content-Type deve ser application/pdf");
        }

        var nomeImpressora = impressoras.ObterNomeImpressoraPadrao();
        if (string.IsNullOrEmpty(nomeImpressora))
        {
            return ImprimirPdfResultado.Erro(500, "Nenhuma impressora padrão configurada no Windows");
        }

        var resultado = await printer.ImprimirAsync(corpo, nomeImpressora, ct);
        return resultado.Sucesso
            ? ImprimirPdfResultado.Ok()
            : ImprimirPdfResultado.Erro(500, resultado.Mensagem ?? "Falha ao imprimir");
    }
}
