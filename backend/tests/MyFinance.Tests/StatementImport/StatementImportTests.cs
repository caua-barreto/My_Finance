// =====================================================================
// STATEMENT IMPORT TESTS (do arquivo às propostas)
// =====================================================================

using System.Text;
using Microsoft.EntityFrameworkCore;
using MyFinance.Application.Ai;
using MyFinance.Application.Proposals;
using MyFinance.Application.StatementImport;
using MyFinance.Application.StatementImport.Dtos;
using MyFinance.Domain.Transactions;
using MyFinance.Infrastructure.Data;
using MyFinance.Tests.Support;

namespace MyFinance.Tests.StatementImport;

public class StatementImportTests
{
    [Fact]
    public async Task Import_saves_nothing_and_reimport_marks_duplicates()
    {
        await using var db = await TestDatabase.CreateAsync();
        var service = SampleFiles.Service(db);

        var first = await service.ImportAsync("extrato.ofx", Encoding.UTF8.GetBytes(SampleFiles.Ofx), default);
        Assert.Equal(3, first.Proposals.Count);
        Assert.Empty(await db.Transactions.ToListAsync());               // nada gravado
        Assert.All(first.Proposals, p => Assert.False(p.IsDuplicate));
        Assert.Equal(TransactionType.Income, first.Proposals[1].Transaction!.Type);
        Assert.Equal("Alimentação fora", first.Proposals[0].Transaction!.Category);

        var applier = new ProposalApplier(db, new FixedClock());
        Assert.Empty(await applier.ValidateAsync(first.Proposals, default));
        await applier.ApplyAsync(first.Proposals, default);
        Assert.All(await db.Transactions.ToListAsync(), t => Assert.Equal("importacao", t.Source));

        var second = await service.ImportAsync("extrato.ofx", Encoding.UTF8.GetBytes(SampleFiles.Ofx), default);
        Assert.All(second.Proposals, p => Assert.True(p.IsDuplicate));
        Assert.Contains(second.Warnings, a => a.Contains("já parecem existir"));
    }

    [Fact]
    public async Task Same_amount_one_day_apart_counts_as_duplicate()
    {
        await using var db = await TestDatabase.CreateAsync();
        db.Transactions.Add(TestDatabase.Transaction("iFood", 45.90m, new DateTime(2026, 12, 4)));
        await db.SaveChangesAsync();

        var r = await SampleFiles.Service(db).ImportAsync("extrato.ofx", Encoding.UTF8.GetBytes(SampleFiles.Ofx), default);

        Assert.True(r.Proposals.Single(p => p.Transaction!.Amount == 45.90m).IsDuplicate);
        Assert.False(r.Proposals.Single(p => p.Transaction!.Amount == 8500m).IsDuplicate);
    }

    [Fact]
    public async Task Future_dates_are_skipped_with_a_warning()
    {
        await using var db = await TestDatabase.CreateAsync();
        var csv = "Data;Descrição;Valor\n03/12/2026;Mercado;-100,00\n03/01/2027;Parcela 2/3;-50,00\n";

        var r = await SampleFiles.Service(db).ImportAsync("extrato.csv", Encoding.UTF8.GetBytes(csv), default);

        Assert.Single(r.Proposals);
        Assert.Contains(r.Warnings, a => a.Contains("data futura"));
    }

    [Fact]
    public async Task Import_from_the_income_tab_keeps_income()
    {
        await using var db = await TestDatabase.CreateAsync();
        var csv = "Data;Descrição;Valor\n05/12/2026;Salário;8500,00\n";

        var r = await SampleFiles.Service(db).ImportAsync("receitas.csv", Encoding.UTF8.GetBytes(csv), default, tab: "receita");

        Assert.Equal(TransactionType.Income, Assert.Single(r.Proposals).Transaction!.Type);
    }

    [Fact]
    public async Task Unknown_format_and_pdf_without_key_have_clear_messages()
    {
        await using var db = await TestDatabase.CreateAsync();
        var withoutKey = new ProviderWithoutKey();

        var format = await Assert.ThrowsAsync<InvalidFileException>(() =>
            SampleFiles.Service(db).ImportAsync("foto.gif", [1, 2, 3], default));
        var pdf = await Assert.ThrowsAsync<InvalidFileException>(() =>
            SampleFiles.Service(db, withoutKey).ImportAsync("fatura.pdf", [1, 2, 3], default));

        Assert.Contains("Formato não suportado", format.Message);
        Assert.Contains("DeepSeek", pdf.Message);
    }

    [Fact]
    public async Task Pdf_with_text_goes_to_the_ai_and_returns_as_proposals()
    {
        await using var db = await TestDatabase.CreateAsync();
        var builder = new UglyToad.PdfPig.Writer.PdfDocumentBuilder();
        var page = builder.AddPage(UglyToad.PdfPig.Content.PageSize.A4);
        var font = builder.AddStandard14Font(UglyToad.PdfPig.Fonts.Standard14Fonts.Standard14Font.Helvetica);
        page.AddText("03/12 IFOOD RESTAURANTE 45,90 - 04/12 UBER TRIP 23,40", 10, new UglyToad.PdfPig.Core.PdfPoint(40, 700), font);
        var ia = new ScriptedAiProvider("""{"lancamentos":[{"data":"2026-12-03","descricao":"IFOOD","valor":-45.9,"categoria":"Alimentação fora"},{"data":"2026-12-04","descricao":"UBER","valor":-23.4}]}""");

        var r = await SampleFiles.Service(db, ia).ImportAsync("fatura.pdf", builder.Build(), default);

        Assert.Equal("pdf-texto", r.Source);
        Assert.Equal(2, r.Proposals.Count);
        Assert.Equal("Transporte", r.Proposals[1].Transaction!.Category);   // sem categoria da IA: regra local
        var sent = ia.Received.Single()[1].Content;
        Assert.Contains("<<<ARQUIVO>>>", sent);
        Assert.Contains("IFOOD RESTAURANTE", sent);
    }

    [Fact]
    public async Task Image_uses_local_ocr_and_only_the_text_goes_to_the_ai()
    {
        await using var db = await TestDatabase.CreateAsync();
        var ia = new ScriptedAiProvider("""{"lancamentos":[{"data":"2026-12-03","descricao":"Padaria","valor":-12}]}""");

        var r = await SampleFiles.Service(db, ia, new FakeOcrEngine("03/12 Padaria 12,00")).ImportAsync("print.png", [0x89, 0x50], default);

        Assert.Equal("ocr", r.Source);
        Assert.Single(r.Proposals);
        Assert.Contains("03/12 Padaria 12,00", ia.Received.Single()[1].Content);
    }

    private class ProviderWithoutKey : IAiProvider
    {
        public bool IsConfigured => false;
        public Task<string> CompleteAsync(IReadOnlyList<AiMessage> messages, bool json, CancellationToken ct) => throw new InvalidOperationException();
    }
}
