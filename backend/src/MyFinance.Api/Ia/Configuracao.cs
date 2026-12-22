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

namespace MyFinance.API.Ia;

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

public class AnaliseOpcoes
{
    public const string Secao = "Analise";

    public int CacheMinutos { get; set; } = 60;
    public int TentativasExtras { get; set; } = 1;
    public int MaxTopicos { get; set; } = 5;
    public int MaxInsights { get; set; } = 4;
    public int MaxSugestoesDeMetas { get; set; } = 3;
    /// <summary>true: o Resumo lê as análises das 4 áreas (fan-in). false: 1 chamada só.</summary>
    public bool ResumoUsaEspecialistas { get; set; } = true;
    /// <summary>Quantos destaques cada área entrega ao Resumo.</summary>
    public int MaxDestaquesParaResumo { get; set; } = 4;
}

public class ConversaOpcoes
{
    public const string Secao = "Conversa";

    public int MensagensDeHistorico { get; set; } = 12;
    public int TamanhoMaximoDaPergunta { get; set; } = 1000;
}

public class SystemPromptOpcoes
{
    public const string Secao = "SystemPrompt";

    public List<string> Regras { get; set; } = [];
    public Dictionary<string, List<string>> Secoes { get; set; } = [];
    public List<string> FormatoAnalise { get; set; } = [];
    public List<string> FormatoConversa { get; set; } = [];
    public string AberturaDaConversa { get; set; } = "Entendi os dados. Pode perguntar.";
    public string CabecalhoDosFatos { get; set; } = "FOLHA DE FATOS (dados da pessoa, já calculados):";
    /// <summary>Título do bloco com os destaques das 4 áreas, enviado ao Resumo.</summary>
    public string CabecalhoDasAreas { get; set; } = "";
    /// <summary>Regras extras do chat quando ele pode usar ferramentas (buscar e propor mudanças).</summary>
    public List<string> FerramentasDoChat { get; set; } = [];
    /// <summary>Prompt que transforma o texto de um extrato (PDF ou OCR) em lançamentos JSON.</summary>
    public List<string> ExtracaoDeExtrato { get; set; } = [];
    /// <summary>Prompt que descobre quais colunas de uma planilha são data, valor e descrição.</summary>
    public List<string> MapeamentoDeColunas { get; set; } = [];

    /// <summary>Junta as linhas de um texto do arquivo.</summary>
    public static string Juntar(IEnumerable<string>? linhas) => string.Join("\n", linhas ?? []).Trim();
}

// ---------- Validação (partida e recarga) ----------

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
        return Resultado(erros, "configs.json");
    }

    internal static ValidateOptionsResult Resultado(List<string> erros, string arquivo) =>
        erros.Count == 0 ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(erros.Select(e => $"[{arquivo}] {e}"));
}

public class ValidarAnalise : IValidateOptions<AnaliseOpcoes>
{
    public ValidateOptionsResult Validate(string? name, AnaliseOpcoes o)
    {
        var erros = new List<string>();
        if (o.CacheMinutos < 0) erros.Add("Analise.CacheMinutos não pode ser negativo (0 desliga o cache).");
        if (o.TentativasExtras < 0) erros.Add("Analise.TentativasExtras não pode ser negativo.");
        if (o.MaxTopicos <= 0) erros.Add("Analise.MaxTopicos precisa ser maior que zero.");
        if (o.MaxInsights < 0) erros.Add("Analise.MaxInsights não pode ser negativo.");
        if (o.MaxSugestoesDeMetas < 0) erros.Add("Analise.MaxSugestoesDeMetas não pode ser negativo.");
        if (o.MaxDestaquesParaResumo < 0) erros.Add("Analise.MaxDestaquesParaResumo não pode ser negativo.");
        return ValidarDeepSeek.Resultado(erros, "configs.json");
    }
}

public class ValidarConversa : IValidateOptions<ConversaOpcoes>
{
    public ValidateOptionsResult Validate(string? name, ConversaOpcoes o)
    {
        var erros = new List<string>();
        if (o.MensagensDeHistorico < 0) erros.Add("Conversa.MensagensDeHistorico não pode ser negativo.");
        if (o.TamanhoMaximoDaPergunta <= 0) erros.Add("Conversa.TamanhoMaximoDaPergunta precisa ser maior que zero.");
        return ValidarDeepSeek.Resultado(erros, "configs.json");
    }
}

public class ValidarSystemPrompt : IValidateOptions<SystemPromptOpcoes>
{
    public ValidateOptionsResult Validate(string? name, SystemPromptOpcoes o)
    {
        var erros = new List<string>();
        if (SystemPromptOpcoes.Juntar(o.Regras).Length == 0) erros.Add("SystemPrompt.Regras está vazio.");
        foreach (var secao in Especialistas.Especialistas.Secoes)
            if (!o.Secoes.TryGetValue(secao, out var linhas) || SystemPromptOpcoes.Juntar(linhas).Length == 0)
                erros.Add($"SystemPrompt.Secoes.{secao} está faltando ou vazio.");
        var formato = SystemPromptOpcoes.Juntar(o.FormatoAnalise);
        if (formato.Length == 0) erros.Add("SystemPrompt.FormatoAnalise está vazio.");
        else if (!formato.Contains("json", StringComparison.OrdinalIgnoreCase))
            erros.Add("SystemPrompt.FormatoAnalise precisa conter a palavra 'json' (exigência do DeepSeek).");
        if (SystemPromptOpcoes.Juntar(o.FormatoConversa).Length == 0) erros.Add("SystemPrompt.FormatoConversa está vazio.");
        if (string.IsNullOrWhiteSpace(o.CabecalhoDasAreas)) erros.Add("SystemPrompt.CabecalhoDasAreas está vazio.");
        if (SystemPromptOpcoes.Juntar(o.FerramentasDoChat).Length == 0) erros.Add("SystemPrompt.FerramentasDoChat está vazio.");
        foreach (var (nome, linhas) in new[] { ("ExtracaoDeExtrato", o.ExtracaoDeExtrato), ("MapeamentoDeColunas", o.MapeamentoDeColunas) })
        {
            var texto = SystemPromptOpcoes.Juntar(linhas);
            if (texto.Length == 0) erros.Add($"SystemPrompt.{nome} está vazio.");
            else if (!texto.Contains("json", StringComparison.OrdinalIgnoreCase))
                erros.Add($"SystemPrompt.{nome} precisa conter a palavra 'json' (exigência do DeepSeek).");
        }
        return ValidarDeepSeek.Resultado(erros, "system_prompt.json");
    }
}
