using Microsoft.Win32;

namespace AgenteImpressao;

/// <summary>
/// HKCU (não HKLM) — nunca exige UAC/admin. Ver SPEC seção 2: a estação de
/// PDV fica sempre logada no mesmo usuário Windows, então autostart por
/// usuário é suficiente e mais simples que um Windows Service.
/// </summary>
public static class Autostart
{
    private const string ChaveRun = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string NomeValor = "FRPrinter";

    public static void Garantir()
    {
        var caminhoExe = Environment.ProcessPath;
        if (string.IsNullOrEmpty(caminhoExe)) return;

        using var chave = Registry.CurrentUser.OpenSubKey(ChaveRun, writable: true);
        if (chave?.GetValue(NomeValor) as string == caminhoExe) return;

        chave?.SetValue(NomeValor, $"\"{caminhoExe}\"");
    }
}
