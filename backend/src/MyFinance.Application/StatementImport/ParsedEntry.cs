// =====================================================================
// IMPORTAÇÃO: tipos comuns e conversões de texto
//
// Todo leitor (OFX, CSV, Excel, PDF, OCR) devolve LancamentoLido:
//   valor NEGATIVO = saída (despesa) · POSITIVO = entrada (receita)
// O ServicoDeImportacao transforma isso em Propostas para a tela de revisão.
// =====================================================================

namespace MyFinance.Application.StatementImport;

public record LancamentoLido(DateTime Data, decimal Valor, string Descricao, string? Categoria = null);

/// <summary>origem: ofx, csv, excel, pdf-texto ou ocr.</summary>
public record ResultadoDaLeitura(List<LancamentoLido> Lancamentos, List<string> Avisos, string Origem);

/// <summary>Arquivo que não deu para ler; a mensagem vai pronta para a tela.</summary>
public class ArquivoInvalidoException(string mensagem) : Exception(mensagem);
