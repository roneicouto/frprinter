using System.Text;
using AgenteImpressao.Core.Printing;
using Xunit;

namespace AgenteImpressao.Core.Tests;

public class EscalaImpressaoTests
{
    private static byte[] Pdf(params string[] caixas) =>
        Encoding.Latin1.GetBytes("%PDF-1.4\n" + string.Concat(caixas.Select(c => $"<< /Type /Page /MediaBox {c} >>\n")));

    [Theory]
    [InlineData("[0 0 226.77 841.89]")]        // nota-bobina (80 x 297 mm)
    [InlineData("[ 0 0 226.8 841.92 ]")]       // DANFC-e do Chromium
    [InlineData("[0 0 226.77 425.2]")]         // cupom curto
    public void CupomDe80mm_ReduzParaCaberNaAreaImprimivel(string caixa) =>
        Assert.Equal("shrink", EscalaImpressao.Definir(Pdf(caixa)));

    [Theory]
    [InlineData("[0 0 595.28 841.89]")]        // A4
    [InlineData("[0 0 297.64 70.87]")]         // etiqueta 105 mm
    [InlineData("[0 0 113.39 85.04]")]         // etiqueta 40 mm
    [InlineData("[0 0 226.77 1400]")]          // mais longo que o papel: encolher deixaria ilegível
    public void DemaisDocumentos_MantemEscalaOriginal(string caixa) =>
        Assert.Equal("noscale", EscalaImpressao.Definir(Pdf(caixa)));

    [Fact]
    public void PaginasDeTamanhosDiferentes_MantemEscalaOriginal() =>
        Assert.Equal("noscale", EscalaImpressao.Definir(Pdf("[0 0 226.77 500]", "[0 0 595.28 841.89]")));

    [Fact]
    public void SemTamanhoDePagina_MantemEscalaOriginal() =>
        Assert.Equal("noscale", EscalaImpressao.Definir(Pdf()));
}
