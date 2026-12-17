//=====================================
// MAPA DO BACKEND
//
// Cliente  →  requisição HTTP  →  API (C#)  →  AppDbContext  →  myfinance.db
// Cliente  ←  resposta JSON    ←  API (C#)  ←  AppDbContext  ←  myfinance.db
//=====================================

// (Using) Bibliotecas/Frameworks puxados

using Microsoft.EntityFrameworkCore;
using MyFinance.API.Data;
using MyFinance.API.Endpoints;
using MyFinance.API.Features;


//=====================================

// (Preparação) Definindo a API / documentação básica que será usada

var builder = WebApplication.CreateBuilder(args); // builder --> prepara a aplicação antes de ela existir

// Serviços --> o que a aplicação vai ter disponível pra usar
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddOpenApi(); // openAPI --> gera a documentação dos endpoints
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddHttpClient<Indicators>();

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
}

app.UseHttpsRedirection(); // quem chamar por HTTP é mandado pro HTTPS

app.UseCors("AngularDev");

app.MapFinanceEndpoints();

app.Run();