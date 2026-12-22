using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using MyFinance.Application.Ai;
using MyFinance.Application.Ai.Analysis;
using MyFinance.Application.Ai.Dtos;
using MyFinance.Application.Ai.Options;
using MyFinance.Application.Ai.Prompts;
using MyFinance.Infrastructure.Ai;

namespace MyFinance.Tests;

/// <summary>IOptionsMonitor com valor trocável, para os testes.</summary>
public class MonitorFixo<T>(T valor) : IOptionsMonitor<T>
{
    public T CurrentValue { get; set; } = valor;
    public T Get(string? name) => CurrentValue;
    public IDisposable? OnChange(Action<T, string?> listener) => null;
}

public class RelogioFixo : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => new(2026, 12, 19, 12, 0, 0, TimeSpan.Zero);
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
}

/// <summary>Lê os configs.json e system_prompt.json reais da raiz do repositório.</summary>
public static class Configuracoes
{
    public static string Raiz()
    {
        var pasta = new DirectoryInfo(AppContext.BaseDirectory);
        while (pasta is not null && !File.Exists(Path.Combine(pasta.FullName, "configs.json")))
            pasta = pasta.Parent;
        return pasta?.FullName ?? throw new FileNotFoundException("configs.json não encontrado acima da pasta de testes.");
    }

    public static IConfiguration Carregar() => new ConfigurationBuilder()
        .AddJsonFile(Path.Combine(Raiz(), "configs.json"))
        .AddJsonFile(Path.Combine(Raiz(), "system_prompt.json"))
        .Build();

    public static T Ler<T>(string secao) where T : new() =>
        Carregar().GetSection(secao).Get<T>() ?? new T();

    public static AnalistaIA CriarAnalista(
        IProvedorIA provedor,
        ChamadasEmAndamento? emAndamento = null,
        MonitorFixo<SystemPromptOpcoes>? prompt = null,
        IMemoryCache? cache = null,
        Action<AnaliseOpcoes>? analise = null)
    {
        var opcoesDeAnalise = Ler<AnaliseOpcoes>(AnaliseOpcoes.Secao);
        analise?.Invoke(opcoesDeAnalise);
        return new(provedor,
            new Especialistas(prompt ?? new MonitorFixo<SystemPromptOpcoes>(Ler<SystemPromptOpcoes>(SystemPromptOpcoes.Secao))),
            cache ?? new MemoryCache(new MemoryCacheOptions()),
            emAndamento ?? new ChamadasEmAndamento(),
            new MonitorFixo<AnaliseOpcoes>(opcoesDeAnalise),
            new MonitorFixo<DeepSeekOpcoes>(Ler<DeepSeekOpcoes>(DeepSeekOpcoes.Secao)),
            new RelogioFixo(),
            NullLogger<AnalistaIA>.Instance);
    }
}

public class ArquivosDeConfiguracaoTests
{
    [Fact]
    public void Configs_json_e_lido_e_e_valido()
    {
        var o = Configuracoes.Ler<DeepSeekOpcoes>(DeepSeekOpcoes.Secao);

        Assert.False(string.IsNullOrWhiteSpace(o.Modelo));
        Assert.True(new ValidarDeepSeek().Validate(null, o).Succeeded);
        Assert.True(new ValidarAnalise().Validate(null, Configuracoes.Ler<AnaliseOpcoes>(AnaliseOpcoes.Secao)).Succeeded);
        Assert.True(new ValidarConversa().Validate(null, Configuracoes.Ler<ConversaOpcoes>(ConversaOpcoes.Secao)).Succeeded);
        Assert.Null(o.ApiKey); // a chave nunca fica no arquivo
    }

    [Fact]
    public void System_prompt_json_tem_as_cinco_secoes_e_pede_json()
    {
        var p = Configuracoes.Ler<SystemPromptOpcoes>(SystemPromptOpcoes.Secao);

        var resultado = new ValidarSystemPrompt().Validate(null, p);

        Assert.True(resultado.Succeeded, resultado.FailureMessage);
        Assert.Equal(Especialistas.Secoes.OrderBy(s => s), p.Secoes.Keys.OrderBy(s => s));
    }

    [Fact]
    public void Validador_aponta_secao_faltando_e_formato_sem_json()
    {
        var p = Configuracoes.Ler<SystemPromptOpcoes>(SystemPromptOpcoes.Secao);
        p.Secoes.Remove("metas");
        p.FormatoAnalise = ["Responda com um objeto."];

        var resultado = new ValidarSystemPrompt().Validate(null, p);

        Assert.False(resultado.Succeeded);
        Assert.Contains("SystemPrompt.Secoes.metas", resultado.FailureMessage);
        Assert.Contains("'json'", resultado.FailureMessage);
    }

    [Fact]
    public void Corpo_do_pedido_usa_temperatura_ou_esforco_conforme_o_modo()
    {
        var msgs = new[] { new MensagemIA("user", "oi") };
        var semPensar = DeepSeekProvedor.MontarCorpo(new DeepSeekOpcoes { Temperatura = 0.7 }, msgs, json: true);
        var pensando = DeepSeekProvedor.MontarCorpo(new DeepSeekOpcoes { Pensar = true, EsforcoRaciocinio = "max" }, msgs, json: false);

        Assert.Equal(0.7, (double)semPensar["temperature"]!);
        Assert.Equal("json_object", (string)semPensar["response_format"]!["type"]!);
        Assert.Equal("disabled", (string)semPensar["thinking"]!["type"]!);
        Assert.Null(pensando["temperature"]);
        Assert.Equal("max", (string)pensando["reasoning_effort"]!);
        Assert.Equal("enabled", (string)pensando["thinking"]!["type"]!);
    }

    [Fact]
    public void Editar_o_prompt_muda_a_chave_do_cache()
    {
        var prompt = new MonitorFixo<SystemPromptOpcoes>(Configuracoes.Ler<SystemPromptOpcoes>(SystemPromptOpcoes.Secao));
        var analista = Configuracoes.CriarAnalista(new ProvedorSegurado(), prompt: prompt);
        var ctx = new ContextoFinanceiro("dez/26");
        var hoje = new DateOnly(2026, 12, 19);

        var antes = analista.ChaveDoCache("despesas", ctx, hoje);
        prompt.CurrentValue = Configuracoes.Ler<SystemPromptOpcoes>(SystemPromptOpcoes.Secao);
        prompt.CurrentValue.Regras.Add("- Seja ainda mais breve.");

        Assert.NotEqual(antes, analista.ChaveDoCache("despesas", ctx, hoje));
    }
}

/// <summary>Provedor que só responde quando o teste libera.</summary>
public class ProvedorSegurado : IProvedorIA
{
    private int _chamadas;
    public readonly TaskCompletionSource<string> Resposta = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public int Chamadas => _chamadas;
    public bool Configurado => true;

    public Task<string> CompletarAsync(IReadOnlyList<MensagemIA> mensagens, bool json, CancellationToken ct)
    {
        Interlocked.Increment(ref _chamadas);
        return Resposta.Task;
    }
}

public class ChamadasIguaisTests
{
    private static readonly ContextoFinanceiro Ctx = new("dez/26", Despesas: new(100, 1, [new("Lazer", 100, 100)], null));

    [Fact]
    public async Task Dois_pedidos_iguais_ao_mesmo_tempo_chamam_o_modelo_uma_vez()
    {
        var provedor = new ProvedorSegurado();
        var compartilhadas = new ChamadasEmAndamento();
        var cache = new MemoryCache(new MemoryCacheOptions());
        // Dois "requests" diferentes (AnalistaIA é scoped), mesmo singleton e mesmo cache.
        var a = Configuracoes.CriarAnalista(provedor, compartilhadas, cache: cache).AnalisarAsync("despesas", Ctx, CancellationToken.None);
        var b = Configuracoes.CriarAnalista(provedor, compartilhadas, cache: cache).AnalisarAsync("despesas", Ctx, CancellationToken.None);

        await EsperarAte(() => provedor.Chamadas >= 1);
        provedor.Resposta.SetResult("""{ "topicos": ["Uma vez só."] }""");
        var resultados = await Task.WhenAll(a, b);

        Assert.Equal(1, provedor.Chamadas);
        Assert.Same(resultados[0], resultados[1]);
        Assert.Equal(0, compartilhadas.Quantidade);
    }

    [Fact]
    public async Task Falha_nao_fica_guardada_e_o_proximo_pedido_tenta_de_novo()
    {
        var compartilhadas = new ChamadasEmAndamento();
        var cache = new MemoryCache(new MemoryCacheOptions());

        var falha = new ProvedorSegurado();
        falha.Resposta.SetException(new FalhaDoProvedorException("fora do ar"));
        await Assert.ThrowsAsync<FalhaDoProvedorException>(() =>
            Configuracoes.CriarAnalista(falha, compartilhadas, cache: cache).AnalisarAsync("despesas", Ctx, CancellationToken.None));

        var ok = new ProvedorSegurado();
        ok.Resposta.SetResult("""{ "topicos": ["Voltou."] }""");
        var analise = await Configuracoes.CriarAnalista(ok, compartilhadas, cache: cache).AnalisarAsync("despesas", Ctx, CancellationToken.None);

        Assert.Equal("Voltou.", analise.Topicos[0]);
        Assert.Equal(1, ok.Chamadas);
    }

    [Fact]
    public async Task Cancelar_um_pedido_nao_derruba_o_outro()
    {
        var provedor = new ProvedorSegurado();
        var compartilhadas = new ChamadasEmAndamento();
        var cache = new MemoryCache(new MemoryCacheOptions());
        using var cancelar = new CancellationTokenSource();

        var desistente = Configuracoes.CriarAnalista(provedor, compartilhadas, cache: cache).AnalisarAsync("despesas", Ctx, cancelar.Token);
        var paciente = Configuracoes.CriarAnalista(provedor, compartilhadas, cache: cache).AnalisarAsync("despesas", Ctx, CancellationToken.None);
        await EsperarAte(() => provedor.Chamadas >= 1);

        cancelar.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => desistente);

        provedor.Resposta.SetResult("""{ "topicos": ["Chegou."] }""");
        Assert.Equal("Chegou.", (await paciente).Topicos[0]);
        Assert.Equal(1, provedor.Chamadas);
    }

    private static async Task EsperarAte(Func<bool> condicao)
    {
        for (var i = 0; i < 200 && !condicao(); i++) await Task.Delay(10);
        Assert.True(condicao(), "A condição não foi atingida a tempo.");
    }
}
