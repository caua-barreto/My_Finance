// =====================================================================
// CONFIGURAÇÃO DA IA
//
// Os valores vêm de dois arquivos na raiz do repositório:
//   configs.json        → seções DeepSeek, Analise e Conversa
//   system_prompt.json  → seção SystemPrompt (texto dos prompts)
// A chave de API vem de user-secrets (DeepSeek:ApiKey), nunca dos arquivos.
//
// As classes são lidas com IOptionsMonitor: quando um arquivo muda, o
// próximo pedido já usa o valor novo. Os validadores rodam na partida
// e a cada recarga: um arquivo errado impede a API de subir.
// =====================================================================

using Microsoft.Extensions.Options;
using MyFinance.Application.Common;

namespace MyFinance.Application.Ai.Options;

public class DeepSeekOpcoes
{
    public const string Secao = "DeepSeek";

    public string BaseUrl { get; set; } = "https://api.deepseek.com";
    public string Modelo { get; set; } = "deepseek-flash";
    public int MaxTokens { get; set; } = 1200;
    /// <summary>0 a 2. Só vale com Pensar = false.</summary>
    public double Temperatura { get; set; } = 0.2;
    /// <summary>Modo de raciocínio do DeepSeek. Desligado: mais rápido e barato.</summary>
    public bool Pensar { get; set; }
    /// <summary>low, high ou max. Só vale com Pensar = true.</summary>
    public string EsforcoRaciocinio { get; set; } = "high";
    public int TimeoutSegundos { get; set; } = 60;
    /// <summary>Chamadas ao modelo ao mesmo tempo. Lido só na partida.</summary>
    public int ChamadasSimultaneas { get; set; } = 3;
    /// <summary>Vem de user-secrets ou da variável de ambiente DeepSeek__ApiKey.</summary>
    public string? ApiKey { get; set; }
}

public class ValidarDeepSeek : IValidateOptions<DeepSeekOpcoes>
{
    private static readonly HashSet<string> Esforcos = ["low", "high", "max"];

    public ValidateOptionsResult Validate(string? name, DeepSeekOpcoes o)
    {
        var erros = new List<string>();
        if (!Uri.TryCreate(o.BaseUrl, UriKind.Absolute, out _)) erros.Add("DeepSeek.BaseUrl precisa ser uma URL completa.");
        if (string.IsNullOrWhiteSpace(o.Modelo)) erros.Add("DeepSeek.Modelo está vazio.");
        if (o.MaxTokens <= 0) erros.Add("DeepSeek.MaxTokens precisa ser maior que zero.");
        if (o.Temperatura is < 0 or > 2) erros.Add("DeepSeek.Temperatura precisa estar entre 0 e 2.");
        if (!Esforcos.Contains(o.EsforcoRaciocinio)) erros.Add("DeepSeek.EsforcoRaciocinio precisa ser 'low', 'high' ou 'max'.");
        if (o.TimeoutSegundos <= 0) erros.Add("DeepSeek.TimeoutSegundos precisa ser maior que zero.");
        if (o.ChamadasSimultaneas <= 0) erros.Add("DeepSeek.ChamadasSimultaneas precisa ser maior que zero.");
        return ValidacaoDeOpcoes.Resultado(erros, "configs.json");
    }
}
