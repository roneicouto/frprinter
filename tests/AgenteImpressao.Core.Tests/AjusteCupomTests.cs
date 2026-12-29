using AgenteImpressao.Core.Printing;
using PdfSharp.Drawing;
using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;
using Xunit;

namespace AgenteImpressao.Core.Tests;

public class AjusteCupomTests
{
    private const double Mm = 72 / 25.4;

    private static byte[] Pdf(params (double Largura, double Altura)[] paginas)
    {
        using var doc = new PdfDocument();
        foreach (var (largura, altura) in paginas)
        {
            var pagina = doc.AddPage();
            pagina.Width = XUnit.FromMillimeter(largura);
            pagina.Height = XUnit.FromMillimeter(altura);
            using var g = XGraphics.FromPdfPage(pagina);
            g.DrawRectangle(XBrushes.Black, 10, 10, 50, 20);
        }
        using var saida = new MemoryStream();
        doc.Save(saida);
        return saida.ToArray();
    }

    private static (double Largura, double Altura)[] Medidas(byte[] pdf)
    {
        using var doc = PdfReader.Open(new MemoryStream(pdf), PdfDocumentOpenMode.Import);
        return doc.Pages.Cast<PdfPage>().Select(p => (p.Width.Point / Mm, p.Height.Point / Mm)).ToArray();
    }

    [Fact]
    public void Cupom_ReduzNaEscalaDentroDaAreaImprimivel()
    {
        var saida = Medidas(AjusteCupom.Aplicar(Pdf((80, 297), (80, 100)), 83));

        Assert.Equal(2, saida.Length);
        Assert.All(saida, p => Assert.Equal(72, p.Largura, 1));
        Assert.Equal(297 * 0.83, saida[0].Altura, 1);
        Assert.Equal(100 * 0.83, saida[1].Altura, 1);
    }

    [Fact]
    public void EscalaQuePassaDaAreaImprimivel_UsaALarguraDoConteudo() =>
        Assert.Equal(80 * 0.95, Medidas(AjusteCupom.Aplicar(Pdf((80, 200)), 95))[0].Largura, 1);

    [Theory]
    [InlineData(210, 297)] // A4
    [InlineData(105, 25)]  // etiqueta de 3 colunas
    [InlineData(40, 30)]   // etiqueta
    public void OutrosDocumentos_NaoSaoAlterados(double largura, double altura)
    {
        var pdf = Pdf((largura, altura));
        Assert.Same(pdf, AjusteCupom.Aplicar(pdf, 83));
    }

    [Fact]
    public void Escala100_NaoAlteraOCupom()
    {
        var pdf = Pdf((80, 297));
        Assert.Same(pdf, AjusteCupom.Aplicar(pdf, 100));
    }

    [Fact]
    public void PdfIlegivel_SegueSemAlteracao()
    {
        var pdf = "isto não é um pdf"u8.ToArray();
        Assert.Same(pdf, AjusteCupom.Aplicar(pdf, 83));
    }
}
