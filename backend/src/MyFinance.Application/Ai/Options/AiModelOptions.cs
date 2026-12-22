// =====================================================================
// AI MODEL OPTIONS (configuração do modelo de IA)
//
// CAMADA:    Application (regra do sistema, sem HTTP e sem SQLite).
// USADO POR: DeepSeekProvider, FinancialAnalyst
//
// Seção "DeepSeek" do configs.json (raiz do repositório).
// A chave de API vem de user-secrets (DeepSeek:ApiKey), nunca do arquivo.
//
// As classes desta pasta são lidas com IOptionsMonitor: quando um arquivo muda,
// o próximo pedido já usa o valor novo. Os validadores rodam na partida e a cada
// recarga: um arquivo errado impede a API de subir.
//
// LEGENDA:
//   ConfigurationKeyName = nome da chave no arquivo, que continua em português
// =====================================================================

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using MyFinance.Application.Common;

namespace MyFinance.Application.Ai.Options;

public class AiModelOptions
{
    public const string SectionName = "DeepSeek";

    public string BaseUrl { get; set; } = "https://api.deepseek.com";
    [ConfigurationKeyName("Modelo")]
    public string Model { get; set; } = "deepseek-flash";
    public int MaxTokens { get; set; } = 1200;
    /// <summary>0 a 2. Só vale com Think = false.</summary>
    [ConfigurationKeyName("Temperatura")]
    public double Temperature { get; set; } = 0.2;
    /// <summary>Modo de raciocínio do DeepSeek. Desligado: mais rápido e barato.</summary>
    [ConfigurationKeyName("Pensar")]
    public bool Think { get; set; }
    /// <summary>low, high ou max. Só vale com Think = true.</summary>
    [ConfigurationKeyName("EsforcoRaciocinio")]
    public string ReasoningEffort { get; set; } = "high";
    [ConfigurationKeyName("TimeoutSegundos")]
    public int TimeoutSeconds { get; set; } = 60;
    /// <summary>Chamadas ao modelo ao mesmo tempo. Lido só na partida.</summary>
    [ConfigurationKeyName("ChamadasSimultaneas")]
    public int MaxConcurrentCalls { get; set; } = 3;
    /// <summary>Vem de user-secrets ou da variável de ambiente DeepSeek__ApiKey.</summary>
    public string? ApiKey { get; set; }
}

public class AiModelOptionsValidator : IValidateOptions<AiModelOptions>
{
    private static readonly HashSet<string> ReasoningEfforts = ["low", "high", "max"];

    public ValidateOptionsResult Validate(string? name, AiModelOptions o)
    {
        var errors = new List<string>();
        if (!Uri.TryCreate(o.BaseUrl, UriKind.Absolute, out _)) errors.Add("DeepSeek.BaseUrl precisa ser uma URL completa.");
        if (string.IsNullOrWhiteSpace(o.Model)) errors.Add("DeepSeek.Modelo está vazio.");
        if (o.MaxTokens <= 0) errors.Add("DeepSeek.MaxTokens precisa ser maior que zero.");
        if (o.Temperature is < 0 or > 2) errors.Add("DeepSeek.Temperatura precisa estar entre 0 e 2.");
        if (!ReasoningEfforts.Contains(o.ReasoningEffort)) errors.Add("DeepSeek.EsforcoRaciocinio precisa ser 'low', 'high' ou 'max'.");
        if (o.TimeoutSeconds <= 0) errors.Add("DeepSeek.TimeoutSegundos precisa ser maior que zero.");
        if (o.MaxConcurrentCalls <= 0) errors.Add("DeepSeek.ChamadasSimultaneas precisa ser maior que zero.");
        return OptionsValidation.Result(errors, "configs.json");
    }
}
