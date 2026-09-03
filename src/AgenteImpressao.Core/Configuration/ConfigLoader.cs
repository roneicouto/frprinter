using System.Text.Json;

namespace AgenteImpressao.Core.Configuration;

public sealed record AgenteConfig(int Porta, string[] CorsAllowlist, string? SumatraUrl = null, string? UpdateUrl = null);

/// <summary>
/// Config deliberadamente simples (2 campos) — não justifica trazer
/// Microsoft.Extensions.Configuration para isso. Recebe o conteúdo JSON já
/// lido (embutido como recurso no .exe, não arquivo solto ao lado — ver
/// AgenteImpressao/Program.cs) para o Core continuar sem tocar em disco.
/// appsettings do ambiente, quando existe, substitui o de produção inteiro
/// (não faz merge por campo) — ver appsettings.Development.json.
/// </summary>
public static class ConfigLoader
{
    private static readonly JsonSerializerOptions Options = new() { PropertyNameCaseInsensitive = true };

    public static AgenteConfig Parse(string ambiente, string jsonProducao, string? jsonAmbiente)
    {
        var configProducao = Deserializar(jsonProducao)
            ?? throw new InvalidOperationException("appsettings.json inválido ou vazio");

        if (string.Equals(ambiente, "Production", StringComparison.OrdinalIgnoreCase))
        {
            return configProducao;
        }

        if (jsonAmbiente is null)
        {
            return configProducao;
        }

        return Deserializar(jsonAmbiente) ?? configProducao;
    }

    private static AgenteConfig? Deserializar(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<AgenteConfig>(json, Options);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
