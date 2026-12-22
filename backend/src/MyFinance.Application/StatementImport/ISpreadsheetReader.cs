namespace MyFinance.Application.StatementImport;

/// <summary>Abre uma planilha Excel e devolve as linhas em texto.</summary>
public interface ILeitorDePlanilha
{
    List<string[]> LinhasDoExcel(byte[] bytes);
}
