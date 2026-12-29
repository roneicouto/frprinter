using System.Reflection;
using AgenteImpressao;
using AgenteImpressao.Core.Configuration;
using AgenteImpressao.Core.Cors;
using AgenteImpressao.Core.Endpoints;
using AgenteImpressao.Core.Server;
using AgenteImpressao.Printing;
using Velopack;
using Velopack.Sources;

// Velopack DEVE ser a primeira coisa executada — trata hooks de
// install/uninstall/update antes de qualquer lógica da aplicação.
VelopackApp.Build().Run();

const string NomeMutex = "Global\\FRPrinter";
const string NomeProduto = "FRPrinter";

using var mutex = new Mutex(initiallyOwned: true, NomeMutex, out var criadoAgora);
if (!criadoAgora)
{
    MessageBox.Show(
        "O FRPrinter já está em execução (veja o ícone na bandeja do sistema).",
        NomeProduto,
        MessageBoxButtons.OK,
        MessageBoxIcon.Information);
    return;
}

ApplicationConfiguration.Initialize();

var baseDir = AppContext.BaseDirectory;
var ambiente = Environment.GetEnvironmentVariable("AGENTE_ENVIRONMENT") ?? "Production";
var jsonProducao = LerRecursoEmbutido("appsettings.json");
var jsonAmbiente = string.Equals(ambiente, "Production", StringComparison.OrdinalIgnoreCase)
    ? null
    : LerRecursoEmbutido($"appsettings.{ambiente}.json");
var config = ConfigLoader.Parse(ambiente, jsonProducao, jsonAmbiente);
var versao = Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "0.0.0";

var pastaDados = Path.Combine(
    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
    NomeProduto);
var pastaLogs = Path.Combine(pastaDados, "logs");
Directory.CreateDirectory(pastaLogs);

Autostart.Garantir();

var caminhoSumatra = Path.Combine(pastaDados, "vendor", "SumatraPDF.exe");
if (!GarantirSumatra(caminhoSumatra, config.SumatraUrl, baseDir))
{
    return;
}

var impressoraPadrao = new ImpressoraPadraoWindows();
var escalaCupom = new EscalaCupom(Path.Combine(pastaDados, "escala-cupom.txt"));
var pdfPrinter = new SumatraPdfPrinter(caminhoSumatra, escalaCupom);

var allowlist = new OriginAllowlist(config.CorsAllowlist);
var health = new HealthEndpoint(impressoraPadrao, versao);
var imprimirPdf = new ImprimirPdfEndpoint(impressoraPadrao, pdfPrinter);

using var servidor = new AgenteHttpServer($"http://127.0.0.1:{config.Porta}/", allowlist, health, imprimirPdf);
servidor.Start();

using var tray = new TrayApp(versao, ambiente, config.Porta, impressoraPadrao.ObterNomeImpressoraPadrao, pastaLogs);
tray.AdicionarAjusteEscala(escalaCupom);

// Verificação de atualização — só em Production (em dev não faz sentido checar GitHub Releases).
System.Windows.Forms.Timer? timerUpdate = null;
if (string.Equals(ambiente, "Production", StringComparison.OrdinalIgnoreCase)
    && config.UpdateUrl is not null)
{
    var updateUrl = config.UpdateUrl;

    // Verificação imediata no startup.
    _ = VerificarAtualizacaoAsync(updateUrl, tray, interativo: false);

    // Timer periódico a cada 6 horas — baixa e aplica silenciosamente.
    timerUpdate = new System.Windows.Forms.Timer { Interval = (int)TimeSpan.FromHours(6).TotalMilliseconds };
    timerUpdate.Tick += (_, _) => _ = VerificarAtualizacaoAsync(updateUrl, tray, interativo: false);
    timerUpdate.Start();

    // Botão manual no menu do tray.
    tray.AdicionarBotaoAtualizacao(() => _ = VerificarAtualizacaoAsync(updateUrl, tray, interativo: true));
}

Application.Run();
timerUpdate?.Dispose();

static string LerRecursoEmbutido(string nomeArquivo)
{
    var assembly = Assembly.GetExecutingAssembly();
    var nomeCompleto = assembly.GetManifestResourceNames()
        .SingleOrDefault(n => n.EndsWith($".{nomeArquivo}", StringComparison.Ordinal));
    if (nomeCompleto is null)
    {
        throw new InvalidOperationException($"Recurso embutido não encontrado: {nomeArquivo}");
    }

    using var stream = assembly.GetManifestResourceStream(nomeCompleto)!;
    using var reader = new StreamReader(stream);
    return reader.ReadToEnd();
}

static bool GarantirSumatra(string destino, string? urlDownload, string baseDir)
{
    if (File.Exists(destino))
    {
        return true;
    }

    Directory.CreateDirectory(Path.GetDirectoryName(destino)!);

    var aoLado = Path.Combine(baseDir, "SumatraPDF.exe");
    if (File.Exists(aoLado))
    {
        File.Copy(aoLado, destino);
        return true;
    }

    if (urlDownload is not null)
    {
        try
        {
            using var httpClient = new HttpClient { Timeout = TimeSpan.FromMinutes(2) };
            using var response = httpClient.Send(new HttpRequestMessage(HttpMethod.Get, new Uri(urlDownload)));
            response.EnsureSuccessStatusCode();
            using var contentStream = response.Content.ReadAsStream();
            using var arquivo = File.Create(destino);
            contentStream.CopyTo(arquivo);
            return true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Não foi possível baixar o componente de impressão (SumatraPDF).\n\n" +
                $"Coloque o arquivo SumatraPDF.exe na mesma pasta do FRPrinter.exe e reinicie.\n\n" +
                $"Erro: {ex.Message}",
                NomeProduto, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }
    }

    MessageBox.Show(
        "Componente de impressão (SumatraPDF.exe) não encontrado.\n\n" +
        "Coloque o arquivo SumatraPDF.exe na mesma pasta do FRPrinter.exe e reinicie.",
        NomeProduto, MessageBoxButtons.OK, MessageBoxIcon.Warning);
    return false;
}

static async Task VerificarAtualizacaoAsync(string updateUrl, TrayApp tray, bool interativo)
{
    try
    {
        var source = new GithubSource(updateUrl, accessToken: null, prerelease: false);
        var mgr = new UpdateManager(source);

        if (!mgr.IsInstalled)
        {
            if (interativo)
                MessageBox.Show("Verificação de atualizações disponível apenas na versão instalada.",
                    "FRPrinter", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var novaVersao = await mgr.CheckForUpdatesAsync();
        if (novaVersao is null)
        {
            if (interativo)
                MessageBox.Show("Você já está na versão mais recente.",
                    "FRPrinter", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        await mgr.DownloadUpdatesAsync(novaVersao);

        if (interativo)
        {
            var resposta = MessageBox.Show(
                $"Versão {novaVersao.TargetFullRelease.Version} disponível.\n\nDeseja atualizar agora? O FRPrinter será reiniciado.",
                "Atualização disponível",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (resposta == DialogResult.Yes)
            {
                mgr.ApplyUpdatesAndRestart(novaVersao.TargetFullRelease);
                return;
            }

            tray.MostrarBalao("Atualização pendente",
                $"Versão {novaVersao.TargetFullRelease.Version} será aplicada automaticamente em breve.");
            return;
        }

        // Automático (startup/timer): aplica e reinicia silenciosamente.
        mgr.ApplyUpdatesAndRestart(novaVersao.TargetFullRelease);
    }
    catch
    {
        if (interativo)
            MessageBox.Show("Não foi possível verificar atualizações. Tente novamente mais tarde.",
                "FRPrinter", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }
}
