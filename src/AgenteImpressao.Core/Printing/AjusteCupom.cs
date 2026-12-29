using PdfSharp.Drawing;
using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;

namespace AgenteImpressao.Core.Printing;

/// <summary>
/// A bobina de 80 mm imprime só ~72 mm. O SumatraPDF não aceita escala em %,
/// então o próprio PDF do cupom é redesenhado reduzido, centralizado numa
/// página da largura imprimível, e impresso sem escala. Etiquetas, A4 e PDFs
/// que não dá para ler seguem como vieram.
/// </summary>
public static class AjusteCupom
{
    private const double PontosPorMm = 72 / 25.4;
    private const double LarguraMinima = 75 * PontosPorMm;
    private const double LarguraMaxima = 85 * PontosPorMm;
    private const double LarguraImprimivel = 72 * PontosPorMm;

    public static byte[] Aplicar(byte[] pdfBytes, int escala)
    {
        if (escala >= 100) return pdfBytes;

        try
        {
            using var origem = XPdfForm.FromStream(new MemoryStream(pdfBytes));
            using var destino = new PdfDocument();

            for (var numero = 1; numero <= origem.PageCount; numero++)
            {
                origem.PageNumber = numero;
                if (origem.PointWidth < LarguraMinima || origem.PointWidth > LarguraMaxima) return pdfBytes;

                var largura = origem.PointWidth * escala / 100;
                var altura = origem.PointHeight * escala / 100;
                var pagina = destino.AddPage();
                pagina.Width = XUnit.FromPoint(Math.Max(LarguraImprimivel, largura));
                pagina.Height = XUnit.FromPoint(altura);

                using var g = XGraphics.FromPdfPage(pagina);
                g.DrawImage(origem, (pagina.Width.Point - largura) / 2, 0, largura, altura);
            }

            using var saida = new MemoryStream();
            destino.Save(saida);
            return saida.ToArray();
        }
        catch (Exception)
        {
            // Melhor imprimir o original do que não imprimir o cupom.
            return pdfBytes;
        }
    }
}
