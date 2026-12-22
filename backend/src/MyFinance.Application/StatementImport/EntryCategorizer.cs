// =====================================================================
// ENTRY CATEGORIZER (categorizador, sem IA)
//
// O QUE FAZ: escolhe a categoria de um lançamento importado.
// CAMADA:    Application (regra do sistema, sem HTTP e sem SQLite).
// USADO POR: StatementImportService
//
// ORDEM:
//   1. histórico: a mesma descrição já foi categorizada antes → mesma categoria;
//   2. regras por palavra-chave (ifood → Alimentação fora, uber → Transporte...);
//   3. senão, "Outros" (a pessoa ajusta na revisão).
// =====================================================================

using MyFinance.Domain.Transactions;

namespace MyFinance.Application.StatementImport;

public class EntryCategorizer
{
    private static readonly (string[] Keywords, string Category)[] Rules =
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

    private readonly Dictionary<string, string> _history;

    /// <param name="history">Pares (descrição, categoria) do banco.</param>
    public EntryCategorizer(IEnumerable<(string? Description, string? Category)> history)
    {
        _history = history
            .Where(h => !string.IsNullOrWhiteSpace(h.Description) && !string.IsNullOrWhiteSpace(h.Category))
            .GroupBy(h => TransactionFingerprint.Normalize(h.Description))
            .ToDictionary(g => g.Key, g => g.GroupBy(h => h.Category!).OrderByDescending(c => c.Count()).First().Key);
    }

    public string Categorize(string description, decimal amount)
    {
        var key = TransactionFingerprint.Normalize(description);
        if (_history.TryGetValue(key, out var known)) return known;
        var padded = key + " ";
        foreach (var (keywords, category) in Rules)
            if (keywords.Any(p => padded.Contains(p))) return category;
        return amount > 0 ? "Outras receitas" : "Outros";
    }
}
