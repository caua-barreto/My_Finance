// =====================================================================
// IMPRESSÃO DE UMA TRANSAÇÃO
//
// Um "RG" curto: data + valor + descrição normalizada.
//   03/12/2026 · 45,90 · "IFOOD *Restaurante" → "a1b2c3..."
// Serve para achar duplicados: importar o mesmo extrato duas vezes não repete nada.
// =====================================================================

using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace MyFinance.Domain.Transactions;

public static class Impressao
{
    public static string Calcular(DateTime data, decimal valor, string? descricao)
    {
        var texto = $"{data:yyyy-MM-dd}|{Math.Abs(valor).ToString("0.00", CultureInfo.InvariantCulture)}|{Normalizar(descricao)}";
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(texto));
        return Convert.ToHexString(hash, 0, 8).ToLowerInvariant();
    }

    /// <summary>Minúsculas, sem acento, só letras e números separados por um espaço.</summary>
    public static string Normalizar(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto)) return "";
        var semAcento = new StringBuilder();
        foreach (var c in texto.Normalize(NormalizationForm.FormD))
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                semAcento.Append(char.IsLetterOrDigit(c) ? char.ToLowerInvariant(c) : ' ');
        return string.Join(' ', semAcento.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }
}
