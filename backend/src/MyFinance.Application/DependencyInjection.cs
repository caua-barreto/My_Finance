// =====================================================================
// O QUE A CAMADA APPLICATION OFERECE (injeção de dependência)
//
// O Program.cs chama AddApplication() e não precisa conhecer cada classe.
//
// LEGENDA:
//   Singleton = um só para a aplicação inteira (guarda estado)
//   Scoped    = um por requisição (usa o banco)
// =====================================================================

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using MyFinance.Application.Ai.Analysis;
using MyFinance.Application.Ai.Chat;
using MyFinance.Application.Ai.Options;
using MyFinance.Application.Ai.Prompts;
using MyFinance.Application.Incomes;
using MyFinance.Application.Investments;
using MyFinance.Application.Portfolio;
using MyFinance.Application.Proposals;
using MyFinance.Application.Quotes;
using MyFinance.Application.StatementImport;
using MyFinance.Application.Transactions;

namespace MyFinance.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        AddValidatedOptions(services);

        services.AddSingleton(TimeProvider.System);

        // Cadastros
        services.AddScoped<TransactionService>();
        services.AddScoped<InvestmentService>();
        services.AddScoped<IncomeService>();

        // IA
        services.AddSingleton<ChamadasEmAndamento>();
        services.AddSingleton<Especialistas>();
        services.AddScoped<AnalistaIA>();
        services.AddScoped<ExecutorDeFerramentas>();
        services.AddScoped<AgenteDoChat>();

        // Cotações e carteira
        services.AddSingleton<ServicoDeCotacoes>();
        services.AddScoped<ServicoDeCarteira>();

        // Propostas: chat e importação só mudam o banco por aqui
        services.AddScoped<AplicadorDePropostas>();
        services.AddScoped<ExtratorPorIA>();
        services.AddScoped<ServicoDeImportacao>();

        return services;
    }

    /// <summary>
    /// Liga cada classe de opções à sua seção dos arquivos de configuração.
    /// ValidateOnStart: um valor errado impede a API de subir, em vez de falhar no meio do uso.
    /// </summary>
    private static void AddValidatedOptions(IServiceCollection services)
    {
        services.AddOptions<DeepSeekOpcoes>().BindConfiguration(DeepSeekOpcoes.Secao).ValidateOnStart();
        services.AddOptions<AnaliseOpcoes>().BindConfiguration(AnaliseOpcoes.Secao).ValidateOnStart();
        services.AddOptions<ConversaOpcoes>().BindConfiguration(ConversaOpcoes.Secao).ValidateOnStart();
        services.AddOptions<SystemPromptOpcoes>().BindConfiguration(SystemPromptOpcoes.Secao).ValidateOnStart();
        services.AddOptions<CotacoesOpcoes>().BindConfiguration(CotacoesOpcoes.Secao).ValidateOnStart();

        services.AddSingleton<IValidateOptions<DeepSeekOpcoes>, ValidarDeepSeek>();
        services.AddSingleton<IValidateOptions<AnaliseOpcoes>, ValidarAnalise>();
        services.AddSingleton<IValidateOptions<ConversaOpcoes>, ValidarConversa>();
        services.AddSingleton<IValidateOptions<SystemPromptOpcoes>, ValidarSystemPrompt>();
        services.AddSingleton<IValidateOptions<CotacoesOpcoes>, ValidarCotacoes>();
    }
}
