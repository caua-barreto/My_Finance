// =====================================================================
// EXTRAÇÃO POR IA: texto livre (PDF ou OCR) → lançamentos em JSON.
//
// Proteções:
//   · o texto vai entre <<<ARQUIVO>>> e <<<FIM>>> e o prompt diz que é só dado;
//   · a resposta é conferida item a item (data válida, valor ≠ 0, descrição);
//   · nada disso grava no banco: vira proposta para a pessoa revisar.
// =====================================================================

using System.Text.Json;
using Microsoft.Extensions.Options;
using MyFinance.Application.Ai;
using MyFinance.Application.Ai.Options;
using MyFinance.Application.Common;
using MyFinance.Application.StatementImport.Readers;

namespace MyFinance.Application.StatementImport;

public class ExtratorPorIA(IProvedorIA provedor, IOptionsMonitor<SystemPromptOpcoes> prompts)
{
    private const int MaximoDeCaracteresPorPagina = 12_000;

    public bool Configurado => provedor.Configurado;

    public async Task<List<LancamentoLido>> ExtrairAsync(string texto, int anoProvavel, IReadOnlyCollection<string> categorias, CancellationToken ct)
    {
        if (texto.Length > MaximoDeCaracteresPorPagina) texto = texto[..MaximoDeCaracteresPorPagina];
        var usuario =
            $"ANO_PROVAVEL: {anoProvavel}\n" +
            $"CATEGORIAS_EXISTENTES: {string.Join(", ", categorias.Take(40))}\n\n" +
            $"<<<ARQUIVO>>>\n{texto.Replace("<<<FIM>>>", "")}\n<<<FIM>>>";

        var resposta = await provedor.CompletarAsync(
            [new("system", SystemPromptOpcoes.Juntar(prompts.CurrentValue.ExtracaoDeExtrato)), new("user", usuario)],
            json: true, ct);
        return Ler(resposta);
    }

    public async Task<MapaDeColunas?> MapearColunasAsync(string amostra, CancellationToken ct)
    {
        var resposta = await provedor.CompletarAsync(
            [
                new("system", SystemPromptOpcoes.Juntar(prompts.CurrentValue.MapeamentoDeColunas)),
                new("user", $"<<<ARQUIVO>>>\n{amostra.Replace("<<<FIM>>>", "")}\n<<<FIM>>>"),
            ],
            json: true, ct);
        try
        {
            using var doc = JsonDocument.Parse(resposta);
            int? Indice(string nome) =>
                doc.RootElement.TryGetProperty(nome, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var i) && i >= 0 ? i : null;
            var data = Indice("data");
            var descricao = Indice("descricao");
            var valor = Indice("valor");
            var credito = Indice("credito");
            var debito = Indice("debito");
            if (data is null || descricao is null || (valor is null && (credito is null || debito is null))) return null;
            return new MapaDeColunas(data.Value, descricao.Value, valor, credito, debito);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>Lê {"lancamentos":[...]} descartando itens incompletos.</summary>
    public static List<LancamentoLido> Ler(string json)
    {
        var lidos = new List<LancamentoLido>();
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("lancamentos", out var lista) || lista.ValueKind != JsonValueKind.Array)
                return lidos;
            foreach (var item in lista.EnumerateArray().Take(500))
            {
                if (item.ValueKind != JsonValueKind.Object) continue;
                string? Texto(string nome) => item.TryGetProperty(nome, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
                var data = Conversao.Data(Texto("data"));
                decimal? valor = item.TryGetProperty("valor", out var v) ? v.ValueKind switch
                {
                    JsonValueKind.Number => v.GetDecimal(),
                    JsonValueKind.String => Conversao.Valor(v.GetString()),
                    _ => null,
                } : null;
                var descricao = Texto("descricao")?.Trim();
                if (data is null || valor is null or 0 || string.IsNullOrWhiteSpace(descricao)) continue;
                var categoria = Texto("categoria")?.Trim();
                lidos.Add(new(data.Value, Math.Round(valor.Value, 2), Cortar(descricao, 120), string.IsNullOrWhiteSpace(categoria) ? null : Cortar(categoria, 40)));
            }
        }
        catch (JsonException) { /* resposta fora do formato: nenhum lançamento */ }
        return lidos;
    }

    private static string Cortar(string s, int max) => s.Length <= max ? s : s[..max];
}
