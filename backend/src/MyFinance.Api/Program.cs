// =====================================================================
// PONTO DE PARTIDA DO BACKEND
//
//   navegador ─► Api (rotas) ─► Application (regras) ─► Domain (entidades)
//                                      │ interfaces
//                                      ▼
//                               Infrastructure ─► SQLite, DeepSeek, brapi, Yahoo, OCR
//
// Este arquivo só monta as peças. O que cada camada registra está no
// DependencyInjection.cs dela.
// =====================================================================

using Scalar.AspNetCore;
using MyFinance.Api.Configuration;
using MyFinance.Api.Endpoints;
using MyFinance.Api.OpenApi;
using MyFinance.Application;
using MyFinance.Infrastructure;
using MyFinance.Infrastructure.Data;

const string AngularDevPolicy = "AngularDev";

// ---------- Serviços ----------

var builder = WebApplication.CreateBuilder(args);

builder.AddProjectConfigurationFiles();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddOpenApi(o => o.AddDocumentTransformer<DocumentacaoDaApi>());
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddCors(options => options.AddPolicy(AngularDevPolicy, policy =>
    policy.WithOrigins("http://localhost:4200").AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

// ---------- Etapas por onde cada requisição passa ----------

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi(); // documentação em /openapi/v1.json
    app.MapScalarApiReference(options => options.WithTitle("MyFinance API")); // tela para testar: /scalar
}

app.UseHttpsRedirection();
app.UseCors(AngularDevPolicy);

// ---------- Rotas ----------

app.MapTransactionEndpoints();
app.MapInvestmentEndpoints();
app.MapIncomeEndpoints();
app.MapIndicatorEndpoints();
app.MapIaEndpoints();
app.MapCotacoesEndpoints();
app.MapPropostasEndpoints();
app.MapImportacaoEndpoints();

// Aplica migrations novas e completa dados antigos antes de atender pedidos.
await PreparacaoDoBanco.PrepararAsync(app.Services);

app.Run();
