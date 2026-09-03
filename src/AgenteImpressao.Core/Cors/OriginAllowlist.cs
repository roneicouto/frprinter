using System.Text.RegularExpressions;

namespace AgenteImpressao.Core.Cors;

/// <summary>
/// Decide se um header Origin pode falar com o agente. A barreira real de
/// isolamento é o bind em 127.0.0.1 (a requisição nunca sai da máquina); esta
/// allowlist é defesa em profundidade contra sites arbitrários que o usuário
/// tenha autorizado via prompt de Local Network Access do navegador.
/// </summary>
public sealed class OriginAllowlist
{
    private readonly IReadOnlyList<Regex> _padroes;

    public OriginAllowlist(IEnumerable<string> padroesRegex)
    {
        _padroes = padroesRegex.Select(p => new Regex(p, RegexOptions.Compiled)).ToList();
    }

    /// <summary>
    /// Sem header Origin não é uma requisição cross-origin de navegador — o
    /// Origin não é algo que um site mal-intencionado consiga omitir a pedido,
    /// então tratamos ausência como chamada local legítima (ex.: tray "testar
    /// impressão").
    /// </summary>
    public bool IsAllowed(string? origin)
    {
        if (string.IsNullOrEmpty(origin)) return true;
        return _padroes.Any(p => p.IsMatch(origin));
    }
}
