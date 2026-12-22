//=====================================
// MAPA DO BACKEND
//
// Cliente  →  requisição HTTP  →  API (C#)  →  AppDbContext  →  myfinance.db
// Cliente  ←  resposta JSON    ←  API (C#)  ←  AppDbContext  ←  myfinance.db
//=====================================

// (Using) Bibliotecas/Frameworks puxados

using Microsoft.EntityFrameworkCore;
using MyFinance.API.Cotacoes;
using MyFinance.API.Data;
using MyFinance.API.Endpoints;
using MyFinance.API.Features;
using MyFinance.API.Ia;
using MyFinance.API.Ia.Provedores;
using Microsoft.Extensions.Options;
using Scalar.AspNetCore;


//=====================================

// (Preparação) Definindo a API / documentação básica que será usada

var builder = WebApplication.CreateBuilder(args); // builder --> prepara a aplicação antes de ela existir

// Serviços --> o que a aplicação vai ter disponível pra usar
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddOpenApi(o => o.AddDocumentTransformer<DocumentacaoDaApi>()); // openAPI --> gera a documentação dos endpoints (aparece no /scalar)
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddHttpClient<Indicators>();

// ---------- IA ----------
// Configuração e prompts ficam na raiz do repositório, fora das pastas dos projetos:
//   configs.json        → modelo, temperatura, limites (seções DeepSeek, Analise, Conversa)
//   system_prompt.json  → texto dos prompts (seção SystemPrompt)
// Os dois são relidos quando mudam. A chave vem de user-secrets ou de DeepSeek__ApiKey.
var raiz = Path.GetFullPath(Path.Combine(builder.Environment.ContentRootPath, "..", "..", ".."));
builder.Configuration
    .AddJsonFile(Path.Combine(raiz, "configs.json"), optional: false, reloadOnChange: true)
    .AddJsonFile(Path.Combine(raiz, "system_prompt.json"), optional: false, reloadOnChange: true);
if (builder.Environment.IsDevelopment())
    builder.Configuration.AddUserSecrets<Program>(optional: true); // de novo, para a chave vencer os arquivos acima
builder.Configuration.AddEnvironmentVariables();

builder.Services.AddOptions<DeepSeekOpcoes>().BindConfiguration(DeepSeekOpcoes.Secao).ValidateOnStart();
builder.Services.AddOptions<AnaliseOpcoes>().BindConfiguration(AnaliseOpcoes.Secao).ValidateOnStart();
builder.Services.AddOptions<ConversaOpcoes>().BindConfiguration(ConversaOpcoes.Secao).ValidateOnStart();
builder.Services.AddOptions<SystemPromptOpcoes>().BindConfiguration(SystemPromptOpcoes.Secao).ValidateOnStart();
builder.Services.AddSingleton<IValidateOptions<DeepSeekOpcoes>, ValidarDeepSeek>();
builder.Services.AddSingleton<IValidateOptions<AnaliseOpcoes>, ValidarAnalise>();
builder.Services.AddSingleton<IValidateOptions<ConversaOpcoes>, ValidarConversa>();
builder.Services.AddSingleton<IValidateOptions<SystemPromptOpcoes>, ValidarSystemPrompt>();

// O timeout de cada chamada vem do configs.json; o do HttpClient fica desligado.
builder.Services.AddHttpClient<IProvedorIA, DeepSeekProvedor>(http => http.Timeout = Timeout.InfiniteTimeSpan);
builder.Services.AddSingleton(sp =>
    new LimiteDeChamadas(sp.GetRequiredService<IOptions<DeepSeekOpcoes>>().Value.ChamadasSimultaneas));
builder.Services.AddSingleton<ChamadasEmAndamento>();
builder.Services.AddSingleton<MyFinance.API.Ia.Especialistas.Especialistas>();
builder.Services.AddMemoryCache();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<AnalistaIA>();
builder.Services.AddScoped<AgenteDoChat>();

// ---------- Cotações ----------
// brapi (principal da B3) e Yahoo (reserva e EUA/moedas). Seção "Cotacoes" do configs.json;
// o token vem de user-secrets (Cotacoes:BrapiToken). As fontes são singletons porque
// guardam estado (fila de uma chamada por vez e pausa da brapi); o HttpClient vem da fábrica.
builder.Services.AddOptions<CotacoesOpcoes>().BindConfiguration(CotacoesOpcoes.Secao).ValidateOnStart();
builder.Services.AddSingleton<IValidateOptions<CotacoesOpcoes>, ValidarCotacoes>();
builder.Services.AddHttpClient(BrapiFonte.Cliente, http => http.Timeout = Timeout.InfiniteTimeSpan);
builder.Services.AddHttpClient(YahooFonte.Cliente, http =>
{
    http.Timeout = Timeout.InfiniteTimeSpan;
    http.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (X11; Linux x86_64) MyFinance/1.0");
});
builder.Services.AddSingleton<BrapiFonte>();
builder.Services.AddSingleton<IFonteDeCotacao>(sp => sp.GetRequiredService<BrapiFonte>()); // ordem importa: brapi primeiro
builder.Services.AddSingleton<IFonteDeCotacao, YahooFonte>();
builder.Services.AddSingleton<ServicoDeCotacoes>();
builder.Services.AddSingleton<ClassificadorDeAtivos>();
builder.Services.AddScoped<ServicoDeCarteira>();

// ---------- Propostas (chat e importação só mudam o banco por aqui) ----------
builder.Services.AddScoped<MyFinance.API.Propostas.AplicadorDePropostas>();
builder.Services.AddSingleton<MyFinance.API.Importacao.IOcr, MyFinance.API.Importacao.TesseractOcr>();
builder.Services.AddScoped<MyFinance.API.Importacao.ExtratorPorIA>();
builder.Services.AddScoped<MyFinance.API.Importacao.ServicoDeImportacao>();

    builder.Services.AddCors(options =>
{
    options.AddPolicy("AngularDev", policy =>
        policy.WithOrigins("http://localhost:4200")
              .AllowAnyHeader()
              .AllowAnyMethod());
});


// Montagem (criando a aplicação com esses serviços)

var app = builder.Build();

//===========================================================


// Pipeline HTTP --> etapas por onde cada requisição passa


if (app.Environment.IsDevelopment()) // só enquanto estou desenvolvendo
{
    app.MapOpenApi(); // publica a documentação em /openapi/v1.json

    // Interface para ver e testar as rotas: http://localhost:5036/scalar
    app.MapScalarApiReference(opcoes => opcoes.WithTitle("MyFinance API"));
}

app.UseHttpsRedirection(); // quem chamar por HTTP é mandado pro HTTPS

app.UseCors("AngularDev");

app.MapFinanceEndpoints();
app.MapIaEndpoints();
app.MapCotacoesEndpoints();
app.MapPropostasEndpoints();
app.MapImportacaoEndpoints();

// Aplica migrations novas e completa dados antigos antes de atender pedidos.
await PreparacaoDoBanco.PrepararAsync(app.Services);

app.Run();