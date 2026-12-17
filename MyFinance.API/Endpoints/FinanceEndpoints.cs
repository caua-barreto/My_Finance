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
            Results.Ok(await db.Transactions.OrderByDescending(t => t.Date).ToListAsync()));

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
        });

        // --- INVESTIMENTOS ---

        // GET /api/investments --> lista renda variável e renda fixa juntas
        api.MapGet("/investments", async (AppDbContext db) =>
            Results.Ok(await db.Investments.ToListAsync()));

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
        });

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
        });

        // --- PERFIL / RENDA ---

        // GET /api/income --> devolve a primeira renda cadastrada (ou nada, se não houver)
        api.MapGet("/income", async (AppDbContext db) =>
            Results.Ok(await db.Incomes.FirstOrDefaultAsync()));

        // POST /api/income --> cadastra uma renda (recebe a classe Income direto, sem DTO)
        api.MapPost("/income", async (Income income, AppDbContext db) =>
        {
            db.Incomes.Add(income);
            await db.SaveChangesAsync();
            return Results.Created($"/api/income/{income.Id}", income);
        });


        // Indicadores ( Dollar, Selic, IPCA, IGPM)

        // GET /api/indicadores
        api.MapGet("/indicadores", async (Indicators indicators) =>
    
         Results.Ok(await indicators.BuscarAsync()));
    }
}