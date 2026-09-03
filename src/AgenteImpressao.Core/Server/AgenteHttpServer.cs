using System.Net;
using System.Text;
using System.Text.Json;
using AgenteImpressao.Core.Cors;
using AgenteImpressao.Core.Endpoints;

namespace AgenteImpressao.Core.Server;

/// <summary>
/// Servidor HTTP local do agente. Bind estrito no prefixo passado pelo
/// chamador — em produção sempre "http://127.0.0.1:9256/", nunca "+"/"*"
/// (0.0.0.0), para que a requisição jamais saia da máquina do usuário.
/// </summary>
public sealed class AgenteHttpServer : IDisposable
{
    private readonly HttpListener _listener = new();
    private readonly OriginAllowlist _allowlist;
    private readonly HealthEndpoint _health;
    private readonly ImprimirPdfEndpoint _imprimirPdf;
    private CancellationTokenSource? _cts;
    private Task? _loop;

    public AgenteHttpServer(
        string prefixo,
        OriginAllowlist allowlist,
        HealthEndpoint health,
        ImprimirPdfEndpoint imprimirPdf)
    {
        _listener.Prefixes.Add(prefixo);
        _allowlist = allowlist;
        _health = health;
        _imprimirPdf = imprimirPdf;
    }

    public void Start()
    {
        _listener.Start();
        _cts = new CancellationTokenSource();
        _loop = Task.Run(() => LoopAsync(_cts.Token));
    }

    public void Stop()
    {
        _cts?.Cancel();
        if (_listener.IsListening) _listener.Stop();
    }

    private async Task LoopAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            HttpListenerContext ctx;
            try
            {
                ctx = await _listener.GetContextAsync();
            }
            catch (Exception) when (ct.IsCancellationRequested || !_listener.IsListening)
            {
                return;
            }

            _ = HandleAsync(ctx, ct);
        }
    }

    private async Task HandleAsync(HttpListenerContext ctx, CancellationToken ct)
    {
        try
        {
            var origin = ctx.Request.Headers["Origin"];
            var permitido = _allowlist.IsAllowed(origin);

            if (!string.IsNullOrEmpty(origin) && permitido)
            {
                ctx.Response.Headers["Access-Control-Allow-Origin"] = origin;
                ctx.Response.Headers["Vary"] = "Origin";
            }

            if (ctx.Request.HttpMethod == "OPTIONS")
            {
                if (!permitido)
                {
                    ctx.Response.StatusCode = 403;
                    ctx.Response.Close();
                    return;
                }

                ctx.Response.Headers["Access-Control-Allow-Methods"] = "GET, POST, OPTIONS";
                ctx.Response.Headers["Access-Control-Allow-Headers"] = "Content-Type";
                ctx.Response.StatusCode = 204;
                ctx.Response.Close();
                return;
            }

            if (!permitido)
            {
                ctx.Response.StatusCode = 403;
                ctx.Response.Close();
                return;
            }

            if (ctx.Request.HttpMethod == "GET" && ctx.Request.Url?.AbsolutePath == "/health")
            {
                await EscreverJsonAsync(ctx.Response, 200, _health.Handle());
                return;
            }

            if (ctx.Request.HttpMethod == "POST" && ctx.Request.Url?.AbsolutePath == "/imprimir/pdf")
            {
                using var ms = new MemoryStream();
                await ctx.Request.InputStream.CopyToAsync(ms, ct);
                var resultado = await _imprimirPdf.HandleAsync(ms.ToArray(), ctx.Request.ContentType, ct);
                await EscreverJsonAsync(
                    ctx.Response,
                    resultado.StatusCode,
                    new { sucesso = resultado.Sucesso, mensagem = resultado.Mensagem });
                return;
            }

            ctx.Response.StatusCode = 404;
            ctx.Response.Close();
        }
        catch (Exception)
        {
            // Qualquer erro inesperado nunca deve derrubar o loop do servidor —
            // o pior caso aceitável é o frontend cair no fallback de PDF.
            try
            {
                ctx.Response.StatusCode = 500;
                ctx.Response.Close();
            }
            catch
            {
                // resposta já pode ter sido fechada/abortada pelo cliente
            }
        }
    }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    private static async Task EscreverJsonAsync(HttpListenerResponse response, int statusCode, object corpo)
    {
        var bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(corpo, JsonOptions));
        response.StatusCode = statusCode;
        response.ContentType = "application/json";
        response.ContentLength64 = bytes.Length;
        await response.OutputStream.WriteAsync(bytes);
        response.Close();
    }

    public void Dispose()
    {
        Stop();
        _listener.Close();
    }
}
