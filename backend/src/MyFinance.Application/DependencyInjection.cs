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
        services.AddSingleton<AnalysisInFlightCalls>();
        services.AddSingleton<SpecialistPrompts>();
        services.AddScoped<FinancialAnalyst>();
        services.AddScoped<ChatToolExecutor>();
        services.AddScoped<ChatAgent>();

        // Cotações e carteira
        services.AddSingleton<QuoteService>();
        services.AddScoped<PortfolioService>();

        // Propostas: chat e importação só mudam o banco por aqui
        services.AddScoped<ProposalApplier>();
        services.AddScoped<AiStatementExtractor>();
        services.AddScoped<StatementImportService>();

        return services;
    }

    /// <summary>
    /// Liga cada classe de opções à sua seção dos arquivos de configuração.
    /// ValidateOnStart: um valor errado impede a API de subir, em vez de falhar no meio do uso.
    /// </summary>
    private static void AddValidatedOptions(IServiceCollection services)
    {
        services.AddOptions<AiModelOptions>().BindConfiguration(AiModelOptions.SectionName).ValidateOnStart();
        services.AddOptions<AnalysisOptions>().BindConfiguration(AnalysisOptions.SectionName).ValidateOnStart();
        services.AddOptions<ChatOptions>().BindConfiguration(ChatOptions.SectionName).ValidateOnStart();
        services.AddOptions<SystemPromptOptions>().BindConfiguration(SystemPromptOptions.SectionName).ValidateOnStart();
        services.AddOptions<QuoteOptions>().BindConfiguration(QuoteOptions.SectionName).ValidateOnStart();

        services.AddSingleton<IValidateOptions<AiModelOptions>, AiModelOptionsValidator>();
        services.AddSingleton<IValidateOptions<AnalysisOptions>, AnalysisOptionsValidator>();
        services.AddSingleton<IValidateOptions<ChatOptions>, ChatOptionsValidator>();
        services.AddSingleton<IValidateOptions<SystemPromptOptions>, SystemPromptOptionsValidator>();
        services.AddSingleton<IValidateOptions<QuoteOptions>, QuoteOptionsValidator>();
    }
}
