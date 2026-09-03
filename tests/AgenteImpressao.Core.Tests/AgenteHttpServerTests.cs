using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using AgenteImpressao.Core.Cors;
using AgenteImpressao.Core.Endpoints;
using AgenteImpressao.Core.Printing;
using AgenteImpressao.Core.Server;
using Xunit;

namespace AgenteImpressao.Core.Tests;

/// <summary>
/// Testes de integração de verdade: sobem o HttpListener num socket real
/// (127.0.0.1) e batem com HttpClient, exatamente como o navegador faria.
/// Rodam em Linux (CI/dev) porque HttpListener é portável para esse cenário
/// simples — só a impressão de fato (Printing/*) é Windows-only.
/// </summary>
public sealed class AgenteHttpServerTests : IAsyncLifetime
{
    private sealed class ImpressoraFalsa(string? nome) : IImpressoraPadraoProvider
    {
        public string? ObterNomeImpressoraPadrao() => nome;
    }

    private sealed class PdfPrinterFalso(ResultadoImpressao resultado) : IPdfPrinter
    {
        public Task<ResultadoImpressao> ImprimirAsync(byte[] pdfBytes, string nomeImpressora, CancellationToken ct)
            => Task.FromResult(resultado);
    }

    private const string OrigemProducao = "https://alfa.frcodelabs.com.br";
    private const string OrigemMaliciosa = "https://evil.com";

    private AgenteHttpServer _server = null!;
    private string _baseUrl = null!;
    private readonly HttpClient _http = new();

    public Task InitializeAsync()
    {
        var porta = ObterPortaLivre();
        _baseUrl = $"http://127.0.0.1:{porta}";

        var allowlist = new OriginAllowlist([@"^https://[a-z0-9-]+\.frcodelabs\.com\.br$"]);
        var health = new HealthEndpoint(new ImpressoraFalsa("EPSON TM-T20"), "1.0.0-teste");
        var imprimir = new ImprimirPdfEndpoint(new ImpressoraFalsa("EPSON TM-T20"), new PdfPrinterFalso(ResultadoImpressao.Ok()));

        _server = new AgenteHttpServer($"{_baseUrl}/", allowlist, health, imprimir);
        _server.Start();
        return Task.CompletedTask;
    }

    public Task DisposeAsync()
    {
        _server.Dispose();
        _http.Dispose();
        return Task.CompletedTask;
    }

    private static int ObterPortaLivre()
    {
        using var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        socket.Bind(new IPEndPoint(IPAddress.Loopback, 0));
        return ((IPEndPoint)socket.LocalEndPoint!).Port;
    }

    [Fact]
    public async Task Health_com_origem_permitida_responde_200_com_CORS()
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, $"{_baseUrl}/health");
        req.Headers.Add("Origin", OrigemProducao);

        var resp = await _http.SendAsync(req);

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        Assert.Equal(OrigemProducao, resp.Headers.GetValues("Access-Control-Allow-Origin").Single());
        var corpo = JsonSerializer.Deserialize<JsonElement>(await resp.Content.ReadAsStringAsync());
        Assert.Equal("ok", corpo.GetProperty("status").GetString());
        Assert.Equal("EPSON TM-T20", corpo.GetProperty("impressoraPadrao").GetString());
    }

    [Fact]
    public async Task Health_com_origem_fora_do_allowlist_responde_403_sem_header_CORS()
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, $"{_baseUrl}/health");
        req.Headers.Add("Origin", OrigemMaliciosa);

        var resp = await _http.SendAsync(req);

        Assert.Equal(HttpStatusCode.Forbidden, resp.StatusCode);
        Assert.False(resp.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task Preflight_OPTIONS_com_origem_permitida_responde_204_com_metodos()
    {
        using var req = new HttpRequestMessage(HttpMethod.Options, $"{_baseUrl}/imprimir/pdf");
        req.Headers.Add("Origin", OrigemProducao);
        req.Headers.Add("Access-Control-Request-Method", "POST");
        req.Headers.Add("Access-Control-Request-Headers", "Content-Type");

        var resp = await _http.SendAsync(req);

        Assert.Equal(HttpStatusCode.NoContent, resp.StatusCode);
        Assert.Equal(OrigemProducao, resp.Headers.GetValues("Access-Control-Allow-Origin").Single());
        Assert.Contains("POST", resp.Headers.GetValues("Access-Control-Allow-Methods").Single());
    }

    [Fact]
    public async Task Preflight_OPTIONS_com_origem_maliciosa_responde_403()
    {
        using var req = new HttpRequestMessage(HttpMethod.Options, $"{_baseUrl}/imprimir/pdf");
        req.Headers.Add("Origin", OrigemMaliciosa);

        var resp = await _http.SendAsync(req);

        Assert.Equal(HttpStatusCode.Forbidden, resp.StatusCode);
    }

    [Fact]
    public async Task Imprimir_pdf_com_origem_permitida_e_corpo_valido_responde_200()
    {
        using var req = new HttpRequestMessage(HttpMethod.Post, $"{_baseUrl}/imprimir/pdf");
        req.Headers.Add("Origin", OrigemProducao);
        req.Content = new ByteArrayContent(Encoding.ASCII.GetBytes("%PDF-1.4 fake"));
        req.Content.Headers.Remove("Content-Type");
        req.Content.Headers.Add("Content-Type", "application/pdf");

        var resp = await _http.SendAsync(req);
        var corpo = JsonSerializer.Deserialize<JsonElement>(await resp.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        Assert.True(corpo.GetProperty("sucesso").GetBoolean());
    }

    [Fact]
    public async Task Rota_desconhecida_responde_404()
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, $"{_baseUrl}/rota-que-nao-existe");
        req.Headers.Add("Origin", OrigemProducao);

        var resp = await _http.SendAsync(req);

        Assert.Equal(HttpStatusCode.NotFound, resp.StatusCode);
    }
}
