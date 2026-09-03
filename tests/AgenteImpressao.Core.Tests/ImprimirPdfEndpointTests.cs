using AgenteImpressao.Core.Endpoints;
using AgenteImpressao.Core.Printing;
using Xunit;

namespace AgenteImpressao.Core.Tests;

public class ImprimirPdfEndpointTests
{
    private sealed class ImpressoraFalsa(string? nome) : IImpressoraPadraoProvider
    {
        public string? ObterNomeImpressoraPadrao() => nome;
    }

    private sealed class PdfPrinterFalso(ResultadoImpressao resultado) : IPdfPrinter
    {
        public byte[]? UltimoPdfRecebido { get; private set; }
        public string? UltimaImpressoraRecebida { get; private set; }

        public Task<ResultadoImpressao> ImprimirAsync(byte[] pdfBytes, string nomeImpressora, CancellationToken ct)
        {
            UltimoPdfRecebido = pdfBytes;
            UltimaImpressoraRecebida = nomeImpressora;
            return Task.FromResult(resultado);
        }
    }

    private static readonly byte[] PdfFake = [0x25, 0x50, 0x44, 0x46]; // "%PDF"

    [Fact]
    public async Task Corpo_vazio_retorna_400()
    {
        var endpoint = new ImprimirPdfEndpoint(new ImpressoraFalsa("EPSON"), new PdfPrinterFalso(ResultadoImpressao.Ok()));

        var resultado = await endpoint.HandleAsync(corpo: [], contentType: "application/pdf", CancellationToken.None);

        Assert.Equal(400, resultado.StatusCode);
        Assert.False(resultado.Sucesso);
    }

    [Fact]
    public async Task Corpo_nulo_retorna_400()
    {
        var endpoint = new ImprimirPdfEndpoint(new ImpressoraFalsa("EPSON"), new PdfPrinterFalso(ResultadoImpressao.Ok()));

        var resultado = await endpoint.HandleAsync(corpo: null, contentType: "application/pdf", CancellationToken.None);

        Assert.Equal(400, resultado.StatusCode);
    }

    [Theory]
    [InlineData("text/plain")]
    [InlineData("application/json")]
    [InlineData(null)]
    public async Task Content_type_diferente_de_application_pdf_retorna_400(string? contentType)
    {
        var endpoint = new ImprimirPdfEndpoint(new ImpressoraFalsa("EPSON"), new PdfPrinterFalso(ResultadoImpressao.Ok()));

        var resultado = await endpoint.HandleAsync(PdfFake, contentType, CancellationToken.None);

        Assert.Equal(400, resultado.StatusCode);
    }

    [Fact]
    public async Task Sem_impressora_padrao_retorna_500_sem_tentar_imprimir()
    {
        var pdfPrinter = new PdfPrinterFalso(ResultadoImpressao.Ok());
        var endpoint = new ImprimirPdfEndpoint(new ImpressoraFalsa(null), pdfPrinter);

        var resultado = await endpoint.HandleAsync(PdfFake, "application/pdf", CancellationToken.None);

        Assert.Equal(500, resultado.StatusCode);
        Assert.Null(pdfPrinter.UltimoPdfRecebido);
    }

    [Fact]
    public async Task Falha_do_impressor_retorna_500_com_mensagem()
    {
        var endpoint = new ImprimirPdfEndpoint(
            new ImpressoraFalsa("EPSON"),
            new PdfPrinterFalso(ResultadoImpressao.Falha("PDFtoPrinter saiu com código 1")));

        var resultado = await endpoint.HandleAsync(PdfFake, "application/pdf", CancellationToken.None);

        Assert.Equal(500, resultado.StatusCode);
        Assert.Equal("PDFtoPrinter saiu com código 1", resultado.Mensagem);
    }

    [Fact]
    public async Task Sucesso_retorna_200_e_repassa_bytes_e_impressora_correta()
    {
        var pdfPrinter = new PdfPrinterFalso(ResultadoImpressao.Ok());
        var endpoint = new ImprimirPdfEndpoint(new ImpressoraFalsa("EPSON TM-T20"), pdfPrinter);

        var resultado = await endpoint.HandleAsync(PdfFake, "application/pdf", CancellationToken.None);

        Assert.Equal(200, resultado.StatusCode);
        Assert.True(resultado.Sucesso);
        Assert.Equal(PdfFake, pdfPrinter.UltimoPdfRecebido);
        Assert.Equal("EPSON TM-T20", pdfPrinter.UltimaImpressoraRecebida);
    }

    [Fact]
    public async Task Content_type_com_charset_ainda_e_aceito()
    {
        // Alguns clientes HTTP anexam parâmetros ao Content-Type; o essencial é o tipo base.
        var endpoint = new ImprimirPdfEndpoint(new ImpressoraFalsa("EPSON"), new PdfPrinterFalso(ResultadoImpressao.Ok()));

        var resultado = await endpoint.HandleAsync(PdfFake, "application/pdf; charset=binary", CancellationToken.None);

        Assert.Equal(200, resultado.StatusCode);
    }
}
