using System.Diagnostics;
using AgenteImpressao.Core.Configuration;
using AgenteImpressao.Core.Printing;

namespace AgenteImpressao.Printing;

/// <summary>
/// Envia o PDF para a impressora via subprocesso SumatraPDF.exe (vendor/,
/// binário portátil commitado no repo, versão pinada — ver SPEC seção 2).
/// Reaproveita o mesmo driver GDI/Windows que a impressão manual pelo
/// navegador já usa hoje; não monta nenhum byte de protocolo de impressora.
///
/// Licença GPLv3 do SumatraPDF: uso aqui é como processo externo separado
/// (subprocesso, sem link/modificação — "mere aggregation"), não gera
/// obrigação de abrir o código do FRPrinter. Pendência de baixo risco para
/// mais adiante: incluir o texto da licença GPLv3 no instalador/distribuição
/// (aviso de atribuição, não é bloqueio técnico).
/// </summary>
public sealed class SumatraPdfPrinter(string caminhoSumatraExe, EscalaCupom escalaCupom) : IPdfPrinter
{
    public async Task<ResultadoImpressao> ImprimirAsync(byte[] pdfBytes, string nomeImpressora, CancellationToken ct)
    {
        var arquivoTemp = Path.Combine(Path.GetTempPath(), "agente-impressao", $"{Guid.NewGuid()}.pdf");
        Directory.CreateDirectory(Path.GetDirectoryName(arquivoTemp)!);

        try
        {
            await File.WriteAllBytesAsync(arquivoTemp, AjusteCupom.Aplicar(pdfBytes, escalaCupom.Ler()), ct);

            using var processo = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = caminhoSumatraExe,
                    // -print-to já faz o SumatraPDF sair sozinho após imprimir
                    // (sem abrir janela); -silent evita qualquer diálogo de erro.
                    ArgumentList = { "-print-to", nomeImpressora, "-print-settings", "noscale", "-silent", arquivoTemp },
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardError = true,
                    RedirectStandardOutput = true,
                },
            };

            processo.Start();
            var stderr = await processo.StandardError.ReadToEndAsync(ct);
            await processo.WaitForExitAsync(ct);

            return processo.ExitCode == 0
                ? ResultadoImpressao.Ok()
                : ResultadoImpressao.Falha($"SumatraPDF saiu com código {processo.ExitCode}: {stderr}");
        }
        catch (Exception ex)
        {
            return ResultadoImpressao.Falha(ex.Message);
        }
        finally
        {
            try { File.Delete(arquivoTemp); } catch { /* melhor esforço — não falha a impressão por isso */ }
        }
    }
}
