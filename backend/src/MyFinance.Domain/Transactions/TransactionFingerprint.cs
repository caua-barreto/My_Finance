// =====================================================================
// TRANSACTION FINGERPRINT (impressão de uma transação)
//
// O QUE FAZ: calcula um "RG" curto: data + valor + descrição normalizada.
//            03/12/2026 · 45,90 · "IFOOD *Restaurante" → "a1b2c3..."
// CAMADA:    Domain (regra pura: não conhece banco, HTTP nem IA).
// USADO POR: TransactionService, ProposalApplier, StatementImportService
//
// Serve para achar duplicadas: importar o mesmo extrato duas vezes não repete nada.
//
// ATENÇÃO: mudar Compute ou Normalize invalida as impressões já gravadas.
// =====================================================================

using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace MyFinance.Domain.Transactions;

public static class TransactionFingerprint
{
    public static string Compute(DateTime date, decimal amount, string? description)
    {
        var text = $"{date:yyyy-MM-dd}|{Math.Abs(amount).ToString("0.00", CultureInfo.InvariantCulture)}|{Normalize(description)}";
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(text));
        return Convert.ToHexString(hash, 0, 8).ToLowerInvariant();
    }

    /// <summary>Minúsculas, sem acento, só letras e números separados por um espaço.</summary>
    public static string Normalize(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return "";
        var withoutAccents = new StringBuilder();
        foreach (var c in text.Normalize(NormalizationForm.FormD))
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                withoutAccents.Append(char.IsLetterOrDigit(c) ? char.ToLowerInvariant(c) : ' ');
        return string.Join(' ', withoutAccents.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }
}
