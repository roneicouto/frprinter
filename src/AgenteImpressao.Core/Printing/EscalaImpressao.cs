using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace AgenteImpressao.Core.Printing;

/// <summary>
/// Escolhe o ajuste de escala do SumatraPDF. A bobina de 80 mm imprime só ~72 mm,
/// então o cupom precisa ser reduzido ("shrink") para não cortar as laterais.
/// Etiquetas, A4 e qualquer PDF não reconhecido seguem sem escala.
/// </summary>
public static partial class EscalaImpressao
{
    private const double PontosPorMm = 72 / 25.4;
    private const double LarguraMinima = 75 * PontosPorMm;
    private const double LarguraMaxima = 85 * PontosPorMm;
    // Acima da altura do papel do driver, "shrink" encolheria o cupom inteiro pela altura.
    private const double AlturaMaxima = 300 * PontosPorMm;

    [GeneratedRegex(@"/MediaBox\s*\[\s*([-\d.]+)\s+([-\d.]+)\s+([-\d.]+)\s+([-\d.]+)\s*\]")]
    private static partial Regex MediaBox();

    public static string Definir(byte[] pdfBytes)
    {
        var paginas = MediaBox().Matches(Encoding.Latin1.GetString(pdfBytes));
        return paginas.Count > 0 && paginas.All(EhCupom) ? "shrink" : "noscale";
    }

    private static bool EhCupom(Match pagina)
    {
        double Valor(int i) => double.Parse(pagina.Groups[i].Value, CultureInfo.InvariantCulture);
        var largura = Valor(3) - Valor(1);
        var altura = Valor(4) - Valor(2);
        return largura >= LarguraMinima && largura <= LarguraMaxima && altura <= AlturaMaxima;
    }
}
