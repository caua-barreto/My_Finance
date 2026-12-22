// =====================================================================
// STATEMENT READERS TESTS (OFX, CSV, Excel, resposta da IA e categorias)
// =====================================================================

using System.Text;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using MyFinance.Application.Common;
using MyFinance.Application.StatementImport;
using MyFinance.Application.StatementImport.Readers;
using MyFinance.Infrastructure.StatementImport;
using MyFinance.Tests.Support;

namespace MyFinance.Tests.StatementImport;

public class StatementReadersTests
{
    [Fact]
    public void Ofx_reads_signed_amount_date_and_description()
    {
        var r = OfxReader.Read(Encoding.UTF8.GetBytes(SampleFiles.Ofx));

        Assert.Equal("ofx", r.Source);
        Assert.Equal(3, r.Entries.Count);
        Assert.Equal(new ParsedEntry(new DateTime(2026, 12, 3), -45.90m, "IFOOD *RESTAURANTE"), r.Entries[0]);
        Assert.Equal(8500m, r.Entries[1].Amount);
        Assert.Equal("Aluguel dezembro", r.Entries[2].Description);
    }

    [Fact]
    public void File_that_is_not_ofx_is_rejected() =>
        Assert.Throws<InvalidFileException>(() => OfxReader.Read(Encoding.UTF8.GetBytes("oi")));

    [Fact]
    public void Csv_with_semicolons_and_brazilian_amounts()
    {
        var csv = "Extrato conta corrente\nData;Histórico;Valor\n03/12/2026;IFOOD;-45,90\n05/12/2026;Salário;8.500,00\n;Saldo do dia;1.000,00\n";
        var rows = TableReader.ReadCsvRows(Encoding.UTF8.GetBytes(csv));
        var (row, map) = TableReader.DetectColumns(rows)!.Value;
        var (entries, warnings) = TableReader.ExtractEntries(rows, row, map);

        Assert.Equal(1, row);
        Assert.Equal([-45.90m, 8500m], entries.Select(l => l.Amount));
        Assert.Contains(warnings, a => a.Contains("ignoradas"));
    }

    [Fact]
    public void Csv_with_commas_quotes_and_credit_and_debit_columns()
    {
        var csv = "date,description,entrada,saida\n2026-12-03,\"Mercado, Pão de Açúcar\",,120.50\n2026-12-04,Pix recebido,300.00,\n";
        var rows = TableReader.ReadCsvRows(Encoding.UTF8.GetBytes(csv));
        var (row, map) = TableReader.DetectColumns(rows)!.Value;
        var (entries, _) = TableReader.ExtractEntries(rows, row, map);

        Assert.Equal("Mercado, Pão de Açúcar", entries[0].Description);
        Assert.Equal([-120.50m, 300m], entries.Select(l => l.Amount));
    }

    [Fact]
    public void Card_bill_with_only_positive_amounts_becomes_expenses_with_a_warning()
    {
        var rows = TableReader.ReadCsvRows(Encoding.UTF8.GetBytes("data,title,amount\n2026-12-03,Uber,23.40\n2026-12-04,Netflix,55.90\n"));
        var (row, map) = TableReader.DetectColumns(rows)!.Value;
        var (entries, warnings) = TableReader.ExtractEntries(rows, row, map);

        Assert.All(entries, l => Assert.True(l.Amount < 0));
        Assert.Contains(warnings, a => a.Contains("fatura"));
    }

    [Fact]
    public void Excel_is_read_with_real_dates_and_numbers()
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("Extrato");
        sheet.Cell(1, 1).Value = "Data"; sheet.Cell(1, 2).Value = "Descrição"; sheet.Cell(1, 3).Value = "Valor";
        sheet.Cell(2, 1).Value = new DateTime(2026, 12, 3); sheet.Cell(2, 2).Value = "Farmácia"; sheet.Cell(2, 3).Value = -89.9;
        var stream = new MemoryStream();
        workbook.SaveAs(stream);

        var rows = new ExcelReader().ReadRows(stream.ToArray());
        var (row, map) = TableReader.DetectColumns(rows)!.Value;
        var (entries, _) = TableReader.ExtractEntries(rows, row, map);

        Assert.Equal(new ParsedEntry(new DateTime(2026, 12, 3), -89.9m, "Farmácia"), Assert.Single(entries));
    }

    // D3: número com 3 casas decimais não pode virar milhar (1.000× maior).
    [Fact]
    public void Excel_with_three_decimals_does_not_become_thousands()
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("Extrato");
        sheet.Cell(1, 1).Value = "Data"; sheet.Cell(1, 2).Value = "Descrição"; sheet.Cell(1, 3).Value = "Valor";
        sheet.Cell(2, 1).Value = new DateTime(2026, 12, 3); sheet.Cell(2, 2).Value = "Gasolina"; sheet.Cell(2, 3).Value = -12.125;
        sheet.Cell(3, 1).Value = new DateTime(2026, 12, 4); sheet.Cell(3, 2).Value = "Aluguel"; sheet.Cell(3, 3).Value = -1255;
        var stream = new MemoryStream();
        workbook.SaveAs(stream);

        var rows = new ExcelReader().ReadRows(stream.ToArray());
        var (row, map) = TableReader.DetectColumns(rows)!.Value;
        var (entries, _) = TableReader.ExtractEntries(rows, row, map);

        Assert.Equal([-12.125m, -1255m], entries.Select(l => l.Amount));
    }

    [Fact]
    public void Ofx_with_three_decimals_does_not_become_thousands()
    {
        var ofx = "<OFX><STMTTRN><DTPOSTED>20261203<TRNAMT>-45.500<MEMO>Posto\n<STMTTRN><DTPOSTED>20261204<TRNAMT>-1.234,56<MEMO>Formato brasileiro\n</BANKTRANLIST></OFX>";
        var r = OfxReader.Read(Encoding.UTF8.GetBytes(ofx));
        Assert.Equal([-45.5m, -1234.56m], r.Entries.Select(l => l.Amount));
    }

    [Fact]
    public void Csv_with_thousands_dot_stays_thousands() =>
        Assert.Equal(1000m, BrazilianTextParser.ParseAmount("1.000"));

    // D4: a regra de "fatura de cartão" não pode inverter receitas.
    [Fact]
    public void Credit_and_debit_columns_are_never_inverted()
    {
        var rows = TableReader.ReadCsvRows(Encoding.UTF8.GetBytes("Data;Histórico;Entrada;Saída\n05/12/2026;Salário;8500,00;\n20/12/2026;Freela;1200,00;\n"));
        var (row, map) = TableReader.DetectColumns(rows)!.Value;
        var (entries, warnings) = TableReader.ExtractEntries(rows, row, map);

        Assert.All(entries, l => Assert.True(l.Amount > 0));
        Assert.DoesNotContain(warnings, a => a.Contains("despesas"));
    }

    [Fact]
    public void All_positive_imported_from_income_stays_income()
    {
        var rows = TableReader.ReadCsvRows(Encoding.UTF8.GetBytes("Data;Descrição;Valor\n05/12/2026;Salário;8500,00\n10/12/2026;Dividendos;120,00\n"));
        var (row, map) = TableReader.DetectColumns(rows)!.Value;

        var (income, incomeWarnings) = TableReader.ExtractEntries(rows, row, map, isIncome: true);
        var (expenses, expenseWarnings) = TableReader.ExtractEntries(rows, row, map);

        Assert.All(income, l => Assert.True(l.Amount > 0));
        Assert.Contains(incomeWarnings, a => a.Contains("receitas"));
        Assert.All(expenses, l => Assert.True(l.Amount < 0));
        Assert.Contains(expenseWarnings, a => a.Contains("despesas"));
    }

    [Fact]
    public void Ai_response_is_checked_item_by_item()
    {
        var parsed = AiStatementExtractor.Parse("""
            {"lancamentos":[
              {"data":"2026-12-03","descricao":"IFOOD","valor":-45.9,"categoria":"Alimentação fora"},
              {"data":"ontem","descricao":"sem data","valor":-10},
              {"data":"2026-12-04","descricao":"","valor":-10},
              {"data":"2026-12-05","descricao":"zero","valor":0},
              {"data":"2026-12-06","descricao":"texto","valor":"-1.234,56"}
            ]}
            """);

        Assert.Equal(["IFOOD", "texto"], parsed.Select(l => l.Description));
        Assert.Equal(-1234.56m, parsed[1].Amount);
        Assert.Empty(AiStatementExtractor.Parse("não é json"));
    }

    [Fact]
    public void Categorizer_uses_history_then_rules()
    {
        var c = new EntryCategorizer([("IFOOD *Restaurante", "Delivery")]);

        Assert.Equal("Delivery", c.Categorize("ifood restaurante", -10));
        Assert.Equal("Alimentação fora", c.Categorize("IFOOD *OUTRO", -10));
        Assert.Equal("Transporte", c.Categorize("UBER *TRIP", -10));
        Assert.Equal("Outros", c.Categorize("Loja qualquer", -10));
        Assert.Equal("Outras receitas", c.Categorize("Loja qualquer", 10));
    }
}
