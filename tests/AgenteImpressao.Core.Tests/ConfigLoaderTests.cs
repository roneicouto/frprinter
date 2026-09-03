using AgenteImpressao.Core.Configuration;
using Xunit;

namespace AgenteImpressao.Core.Tests;

public sealed class ConfigLoaderTests
{
    private const string JsonProducao = """{ "porta": 9256, "corsAllowlist": ["^https://prod\\.com$"], "updateUrl": "https://github.com/roneicouto/frprinter" }""";
    private const string JsonDevelopment = """{ "porta": 9256, "corsAllowlist": ["^https://prod\\.com$", "^http://localhost:5173$"], "sumatraUrl": "http://localhost:5173/downloads/SumatraPDF.exe" }""";

    [Fact]
    public void Ambiente_Production_usa_o_json_de_producao()
    {
        var config = ConfigLoader.Parse("Production", JsonProducao, JsonDevelopment);

        Assert.Equal(9256, config.Porta);
        Assert.Equal(["^https://prod\\.com$"], config.CorsAllowlist);
    }

    [Fact]
    public void Ambiente_Development_usa_o_json_do_ambiente_quando_fornecido()
    {
        var config = ConfigLoader.Parse("Development", JsonProducao, JsonDevelopment);

        Assert.Equal(2, config.CorsAllowlist.Length);
        Assert.Contains("^http://localhost:5173$", config.CorsAllowlist);
    }

    [Fact]
    public void Ambiente_nao_producao_sem_json_proprio_cai_no_de_producao()
    {
        var config = ConfigLoader.Parse("Development", JsonProducao, jsonAmbiente: null);

        Assert.Single(config.CorsAllowlist);
    }

    [Fact]
    public void Json_de_producao_invalido_lanca_excecao_clara()
    {
        Assert.Throws<InvalidOperationException>(() => ConfigLoader.Parse("Production", "", null));
    }

    [Fact]
    public void SumatraUrl_null_quando_nao_informado_no_json()
    {
        var config = ConfigLoader.Parse("Production", JsonProducao, null);

        Assert.Null(config.SumatraUrl);
    }

    [Fact]
    public void SumatraUrl_preenchido_no_ambiente_de_desenvolvimento()
    {
        var config = ConfigLoader.Parse("Development", JsonProducao, JsonDevelopment);

        Assert.Equal("http://localhost:5173/downloads/SumatraPDF.exe", config.SumatraUrl);
    }

    [Fact]
    public void UpdateUrl_preenchido_no_json_de_producao()
    {
        var config = ConfigLoader.Parse("Production", JsonProducao, null);

        Assert.Equal("https://github.com/roneicouto/frprinter", config.UpdateUrl);
    }

    [Fact]
    public void UpdateUrl_null_quando_nao_informado()
    {
        var config = ConfigLoader.Parse("Development", JsonProducao, JsonDevelopment);

        Assert.Null(config.UpdateUrl);
    }
}
