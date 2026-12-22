using MyFinance.Application.Proposals.Dtos;

namespace MyFinance.Application.StatementImport.Dtos;

public record ResultadoDaImportacao(List<Proposta> Propostas, List<string> Avisos, string Origem);
