using System.Globalization;

namespace AgenteImpressao.Core.Configuration;

/// <summary>Escala (%) dos cupons de 80 mm, ajustável pelo menu da bandeja e guardada por computador.</summary>
public sealed class EscalaCupom(string arquivo)
{
    public const int Padrao = 83;
    public const int Minima = 50;
    public const int Maxima = 100;

    public int Ler() =>
        File.Exists(arquivo)
        && int.TryParse(File.ReadAllText(arquivo), NumberStyles.Integer, CultureInfo.InvariantCulture, out var valor)
        && valor is >= Minima and <= Maxima
            ? valor
            : Padrao;

    public void Gravar(int valor) =>
        File.WriteAllText(arquivo, Math.Clamp(valor, Minima, Maxima).ToString(CultureInfo.InvariantCulture));
}
