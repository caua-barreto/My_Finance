using Microsoft.EntityFrameworkCore; // ToListAsync, FirstOrDefaultAsync

using MyFinance.API.Data;     // AppDbContext (ponte com o banco)

using MyFinance.API.Dtos;     // records com o que o cliente pode enviar

using MyFinance.API.Features; // classes que viram tabelas

namespace MyFinance.API.Endpoints;






public static class FinanceEndpoints // lembrando --> static quando não precisa de um new object
{
    public static void MapFinanceEndpoints(this WebApplication app) // this --> permite chamar app.MapFinanceEndpoints()
    {
        var api = app.MapGroup("/api"); // grupo --> todas as rotas abaixo começam com /api

        // --- TRANSAÇÕES ---

        // GET /api/transactions --> lista as transações, da mais recente pra mais antiga
        api.MapGet("/transactions", async (AppDbContext db) =>
            Results.Ok(await db.Transactions.OrderByDescending(t => t.Date).ToListAsync()))
        .WithTags("Transações")
        .WithSummary("Listar transações")
        .WithDescription("""
Devolve todas as receitas e despesas, da mais recente para a mais antiga.

`type`: **1** = receita, **2** = despesa.
""")
        .Produces<List<Transaction>>(StatusCodes.Status200OK);

        // POST /api/transactions --> cria uma transação
        // req vem do JSON enviado, db é entregue pelo ASP.NET 
        api.MapPost("/transactions", async (CreateTransactionRequest req, AppDbContext db) =>
        {
            var transaction = new Transaction // copia os dados do DTO pra classe (o Id é o banco que gera)
            {
                Description = req.Description,
                Amount = req.Amount,
                Date = req.Date,
                Type = req.Type,
                Category = req.Category
            };

            db.Transactions.Add(transaction); // marca pra inserir ( Lembre que é tratado como uma lista)
            await db.SaveChangesAsync();      // grava de fato no banco
            return Results.Created($"/api/transactions/{transaction.Id}", transaction); // 201 = criado
        })
        .WithTags("Transações")
        .WithSummary("Criar transação")
        .WithDescription("""
Grava uma receita ou despesa no banco e devolve a transação com o `id` criado.

- `type`: **1** = receita, **2** = despesa
- `date`: data e hora no formato ISO, ex.: `2026-12-19T12:00:00`
- `category`: texto livre; é o que agrupa os gastos no gráfico e na análise da IA

Atenção: grava de verdade no `myfinance.db`.
""")
        .Produces<Transaction>(StatusCodes.Status201Created);

        // --- INVESTIMENTOS ---

        // GET /api/investments --> lista renda variável e renda fixa juntas
        api.MapGet("/investments", async (AppDbContext db) =>
            Results.Ok(await db.Investments.ToListAsync()))
        .WithTags("Investimentos")
        .WithSummary("Listar investimentos")
        .WithDescription("""
Devolve renda variável e renda fixa juntas. O campo `type` diz qual é cada uma.

Ainda não há preço atual: só quantidade e preço médio de compra.
""")
        .Produces<List<Investment>>(StatusCodes.Status200OK);

        // POST /api/investments/equity --> cria um investimento de renda variável
        api.MapPost("/investments/equity", async (CreateEquityRequest req, AppDbContext db) =>
        {
            if (string.IsNullOrWhiteSpace(req.Ticker))          // validação: ticker é obrigatório
                return Results.BadRequest("O ticker é obrigatório."); // 400 = pedido inválido

            var equity = new Equity
            {
                Ticker = req.Ticker.ToUpperInvariant(), // padroniza em maiúsculas (petr4 --> PETR4)
                Quantity = req.Quantity,
                AveragePrice = req.AveragePrice,
                Date = req.Date,
                Type = InvestmentType.Equity
            };

            db.Equities.Add(equity);
            await db.SaveChangesAsync();
            return Results.Created($"/api/investments/{equity.Id}", equity);
        })
        .WithTags("Investimentos")
        .WithSummary("Criar investimento de renda variável")
        .WithDescription("""
Ações, FIIs, ETFs. O `ticker` é obrigatório e é gravado em maiúsculas (`petr4` → `PETR4`).
""")
        .Produces<Equity>(StatusCodes.Status201Created)
        .Produces<string>(StatusCodes.Status400BadRequest);

        // POST /api/investments/fixed-income --> cria um investimento de renda fixa
        api.MapPost("/investments/fixed-income", async (CreateFixedIncomeRequest req, AppDbContext db) =>
        {
            if (string.IsNullOrWhiteSpace(req.Ticker))          // validação: ticker é obrigatório
                return Results.BadRequest("O ticker é obrigatório."); // 400 = pedido inválido

            var fixedIncome = new FixedIncome
            {
                Ticker = req.Ticker.ToUpperInvariant(), // padroniza em maiúsculas (petr4 --> PETR4)
                Quantity = req.Quantity,
                AveragePrice = req.AveragePrice,
                Date = req.Date,
                LastDate = req.LastDate, // quando o título vence
                PrefixRate = req.PrefixRate,
                PosfixRate = req.PosfixRate,
                Type = InvestmentType.FixedIncome
            };

            db.FixedIncomes.Add(fixedIncome);
            await db.SaveChangesAsync();
            return Results.Created($"/api/investments/{fixedIncome.Id}", fixedIncome);
        })
        .WithTags("Investimentos")
        .WithSummary("Criar investimento de renda fixa")
        .WithDescription("""
CDB, Tesouro, LCI etc. O `ticker` é obrigatório.

- `prefixRate`: taxa prefixada (% ao ano), se houver
- `posfixRate`: % do indexador (ex.: 110 para 110% do CDI), se houver
- `lastDate`: data de vencimento do título
""")
        .Produces<FixedIncome>(StatusCodes.Status201Created)
        .Produces<string>(StatusCodes.Status400BadRequest);

        // --- PERFIL / RENDA ---

        // GET /api/income --> devolve a primeira renda cadastrada (ou nada, se não houver)
        api.MapGet("/income", async (AppDbContext db) =>
            Results.Ok(await db.Incomes.FirstOrDefaultAsync()))
        .WithTags("Perfil e renda")
        .WithSummary("Ver renda cadastrada")
        .WithDescription("""
Devolve a primeira renda cadastrada, ou nada se ainda não houver.
""")
        .Produces<Income>(StatusCodes.Status200OK);

        // POST /api/income --> cadastra uma renda (recebe a classe Income direto, sem DTO)
        api.MapPost("/income", async (Income income, AppDbContext db) =>
        {
            db.Incomes.Add(income);
            await db.SaveChangesAsync();
            return Results.Created($"/api/income/{income.Id}", income);
        })
        .WithTags("Perfil e renda")
        .WithSummary("Cadastrar renda")
        .WithDescription("""
Cadastra a renda mensal e uma descrição livre dos objetivos.
""")
        .Produces<Income>(StatusCodes.Status201Created);


        // Indicadores ( Dollar, Selic, IPCA, IGPM)

        // GET /api/indicadores
        api.MapGet("/indicadores", async (Indicators indicators) =>
    
         Results.Ok(await indicators.BuscarAsync()))
        .WithTags("Indicadores")
        .WithSummary("Indicadores econômicos")
        .WithDescription("""
Busca, ao mesmo tempo, quatro indicadores em APIs públicas:

| Campo | Fonte |
|---|---|
| `dolar` | AwesomeAPI (USD-BRL, compra) |
| `selic` | Banco Central, série 432 (% ao ano) |
| `ipca` | Ipeadata (variação em 12 meses, %) |
| `igpm` | Ipeadata (variação em 12 meses, %) |

Nada é guardado: cada chamada consulta as fontes de novo. Se uma delas falhar, a rota responde 500.
""")
        .Produces<IndicatorsResponse>(StatusCodes.Status200OK);
    }
}