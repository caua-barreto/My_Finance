// =====================================================================
// CATEGORIZADOR (sem IA)
//   1. histórico: a mesma descrição já foi categorizada antes → mesma categoria;
//   2. regras por palavra-chave (ifood → Alimentação fora, uber → Transporte...);
//   3. senão, "Outros" (a pessoa ajusta na revisão).
// =====================================================================

using MyFinance.Domain.Transactions;

namespace MyFinance.Application.StatementImport;

public class Categorizador
{
    private static readonly (string[] Palavras, string Categoria)[] Regras =
    [
        (["ifood", "rappi", "restaurante", "lanchonete", "padaria", "burger", "pizza", "mcdonald", "bar "], "Alimentação fora"),
        (["mercado", "supermercado", "atacadao", "assai", "carrefour", "pao de acucar", "hortifruti"], "Mercado"),
        (["uber", "99app", "99 ", "posto", "combustivel", "shell", "ipiranga", "estacionamento", "metro", "onibus"], "Transporte"),
        (["netflix", "spotify", "prime video", "disney", "youtube", "hbo", "globoplay", "icloud", "google one"], "Assinaturas"),
        (["farmacia", "drogaria", "droga raia", "drogasil", "hospital", "clinica", "laboratorio", "unimed"], "Saúde"),
        (["aluguel"], "Aluguel"),
        (["condominio"], "Condomínio"),
        (["energia", "enel", "cemig", "copel", "light ", "eletropaulo"], "Conta de Luz"),
        (["sabesp", "agua", "saneamento"], "Conta de Água"),
        (["vivo", "claro", "tim ", "oi "], "Telefone"),
        (["internet", "net virtua", "fibra"], "Internet"),
        (["salario", "folha de pagamento", "proventos"], "Salário"),
        (["rendimento", "dividendo", "juros sobre capital"], "Rendimentos"),
        (["cinema", "ingresso", "show", "steam", "playstation"], "Lazer"),
        (["amazon", "mercado livre", "mercadolivre", "shopee", "magalu", "americanas", "aliexpress"], "Compras"),
    ];

    private readonly Dictionary<string, string> _historico;

    /// <param name="historico">Pares (descrição, categoria) do banco.</param>
    public Categorizador(IEnumerable<(string? Descricao, string? Categoria)> historico)
    {
        _historico = historico
            .Where(h => !string.IsNullOrWhiteSpace(h.Descricao) && !string.IsNullOrWhiteSpace(h.Categoria))
            .GroupBy(h => Impressao.Normalizar(h.Descricao))
            .ToDictionary(g => g.Key, g => g.GroupBy(h => h.Categoria!).OrderByDescending(c => c.Count()).First().Key);
    }

    public string Categorizar(string descricao, decimal valor)
    {
        var chave = Impressao.Normalizar(descricao);
        if (_historico.TryGetValue(chave, out var conhecida)) return conhecida;
        var comEspaco = chave + " ";
        foreach (var (palavras, categoria) in Regras)
            if (palavras.Any(p => comEspaco.Contains(p))) return categoria;
        return valor > 0 ? "Outras receitas" : "Outros";
    }
}
