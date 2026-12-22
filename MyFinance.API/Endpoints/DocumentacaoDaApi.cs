// =====================================================================
// DOCUMENTAÇÃO DA API (o que aparece no topo do /scalar)
//
// Título, descrição geral e a explicação de cada grupo de rotas.
// A documentação de cada rota fica junto dela, em FinanceEndpoints.cs e
// IaEndpoints.cs (.WithSummary / .WithDescription).
// =====================================================================

using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace MyFinance.API.Endpoints;

public class DocumentacaoDaApi : IOpenApiDocumentTransformer
{
    private static readonly (string Nome, string Descricao)[] Grupos =
    [
        ("Transações", "Receitas e despesas. É a base de quase todas as telas e das análises da IA."),
        ("Investimentos", "Renda variável (ações, FIIs, ETFs) e renda fixa. Ainda sem cotação atual."),
        ("Perfil e renda", "Renda mensal e objetivos gerais do usuário."),
        ("Indicadores", "Dólar, Selic, IPCA e IGP-M, buscados em APIs públicas."),
        ("Propostas", "Mudanças sugeridas pelo chat ou pela importação. Só são gravadas quando o usuário confirma."),
        ("Importação", "Leitura de extratos (OFX, CSV, Excel, PDF e imagem) em propostas de lançamento."),
        ("Cotações", "Preço atual de ações, FIIs, ETFs, ativos dos EUA e moedas (brapi, com Yahoo Finance como reserva)."),
        ("IA", "Análises em texto e conversa sobre cada aba, geradas pelo DeepSeek a partir de números calculados no C#."),
    ];

    public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
    {
        document.Info = new OpenApiInfo
        {
            Title = "MyFinance API",
            Version = "v1",
            Description = """
                Backend do **MyFinance**: agentes de IA que analisam suas finanças e explicam o que está acontecendo.

                - Os dados ficam num banco SQLite (`myfinance.db`).
                - As rotas de **IA** precisam da chave do DeepSeek: `dotnet user-secrets set "DeepSeek:ApiKey" "<sua chave>"`.
                  Sem ela, respondem **503**.
                - As **cotações** usam o token da brapi: `dotnet user-secrets set "Cotacoes:BrapiToken" "<seu token>"`.
                  Sem ele, os preços vêm do Yahoo Finance.
                - Modelo, temperatura, limites e prompts ficam em `configs.json` e `system_prompt.json`, na raiz do repositório.

                **Atenção:** os pedidos feitos por esta tela são reais. Um `POST` grava no banco, e as rotas de IA gastam créditos do DeepSeek.
                """,
        };

        document.Tags = new HashSet<OpenApiTag>(Grupos.Select(g => new OpenApiTag { Name = g.Nome, Description = g.Descricao }));
        return Task.CompletedTask;
    }
}
