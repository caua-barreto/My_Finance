// =====================================================================
// O QUE A CAMADA INFRASTRUCTURE OFERECE (injeção de dependência)
//
// Aqui cada interface da Application ganha a implementação de verdade:
//   IAppDbContext ........ AppDbContext (SQLite)
//   IAiProvider .......... DeepSeekProvider
//   IQuoteSource ......... BrapiQuoteSource, depois YahooQuoteSource
//   IAssetClassifier ..... BrapiAssetClassifier
//   IEconomicIndicators .. PublicIndicatorsClient
//   ISpreadsheetReader ... ExcelReader
//   IPdfReader ........... PdfReader
//   IOcrEngine ........... TesseractOcrEngine
// =====================================================================

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using MyFinance.Application.Abstractions;
using MyFinance.Application.Ai;
using MyFinance.Application.Ai.Options;
using MyFinance.Application.Indicators;
using MyFinance.Application.Quotes;
using MyFinance.Application.StatementImport;
using MyFinance.Infrastructure.Ai;
using MyFinance.Infrastructure.Data;
using MyFinance.Infrastructure.Indicators;
using MyFinance.Infrastructure.Quotes;
using MyFinance.Infrastructure.StatementImport;

namespace MyFinance.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlite(configuration.GetConnectionString("DefaultConnection")));
        services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());

        services.AddMemoryCache();
        services.AddHttpClient<IEconomicIndicators, PublicIndicatorsClient>();

        AddAi(services);
        AddQuotes(services);

        services.AddSingleton<ISpreadsheetReader, ExcelReader>();
        services.AddSingleton<IPdfReader, PdfReader>();
        services.AddSingleton<IOcrEngine, TesseractOcrEngine>();

        return services;
    }

    private static void AddAi(IServiceCollection services)
    {
        // O timeout de cada chamada vem do configs.json; o do HttpClient fica desligado.
        services.AddHttpClient<IAiProvider, DeepSeekProvider>(http => http.Timeout = Timeout.InfiniteTimeSpan);
        services.AddSingleton(sp =>
            new CallLimiter(sp.GetRequiredService<IOptions<AiModelOptions>>().Value.MaxConcurrentCalls));
    }

    private static void AddQuotes(IServiceCollection services)
    {
        services.AddHttpClient(BrapiQuoteSource.ClientName, http => http.Timeout = Timeout.InfiniteTimeSpan);
        services.AddHttpClient(YahooQuoteSource.ClientName, http =>
        {
            http.Timeout = Timeout.InfiniteTimeSpan;
            http.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (X11; Linux x86_64) MyFinance/1.0");
        });

        // Singletons porque guardam estado: fila de uma chamada por vez e pausa da brapi.
        services.AddSingleton<BrapiQuoteSource>();
        services.AddSingleton<IQuoteSource>(sp => sp.GetRequiredService<BrapiQuoteSource>()); // a ordem importa: brapi primeiro
        services.AddSingleton<IQuoteSource, YahooQuoteSource>();
        services.AddSingleton<IAssetClassifier, BrapiAssetClassifier>();
    }
}
