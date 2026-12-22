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

        services.AddSingleton<ILeitorDePlanilha, LeitorDeExcel>();
        services.AddSingleton<ILeitorDePdf, LeitorDePdf>();
        services.AddSingleton<IOcr, TesseractOcr>();

        return services;
    }

    private static void AddAi(IServiceCollection services)
    {
        // O timeout de cada chamada vem do configs.json; o do HttpClient fica desligado.
        services.AddHttpClient<IProvedorIA, DeepSeekProvedor>(http => http.Timeout = Timeout.InfiniteTimeSpan);
        services.AddSingleton(sp =>
            new LimiteDeChamadas(sp.GetRequiredService<IOptions<DeepSeekOpcoes>>().Value.ChamadasSimultaneas));
    }

    private static void AddQuotes(IServiceCollection services)
    {
        services.AddHttpClient(BrapiFonte.Cliente, http => http.Timeout = Timeout.InfiniteTimeSpan);
        services.AddHttpClient(YahooFonte.Cliente, http =>
        {
            http.Timeout = Timeout.InfiniteTimeSpan;
            http.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (X11; Linux x86_64) MyFinance/1.0");
        });

        // Singletons porque guardam estado: fila de uma chamada por vez e pausa da brapi.
        services.AddSingleton<BrapiFonte>();
        services.AddSingleton<IFonteDeCotacao>(sp => sp.GetRequiredService<BrapiFonte>()); // a ordem importa: brapi primeiro
        services.AddSingleton<IFonteDeCotacao, YahooFonte>();
        services.AddSingleton<IClassificadorDeAtivos, ClassificadorDeAtivos>();
    }
}
