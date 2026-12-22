// =====================================================================
// SAMPLE FILES (extrato OFX de exemplo e serviço de importação montado)
// =====================================================================

using Microsoft.Extensions.Logging.Abstractions;
using MyFinance.Application.Ai;
using MyFinance.Application.Ai.Options;
using MyFinance.Application.StatementImport;
using MyFinance.Infrastructure.Data;
using MyFinance.Infrastructure.StatementImport;

namespace MyFinance.Tests.Support;

public static class SampleFiles
{
    public const string Ofx = """
        OFXHEADER:100
        DATA:OFXSGML
        <OFX><BANKMSGSRSV1><STMTTRNRS><STMTRS><BANKTRANLIST>
        <STMTTRN><TRNTYPE>DEBIT<DTPOSTED>20261203120000[-3:BRT]<TRNAMT>-45.90<MEMO>IFOOD *RESTAURANTE
        <STMTTRN><TRNTYPE>CREDIT<DTPOSTED>20261205<TRNAMT>8500.00<MEMO>SALARIO EMPRESA X
        <STMTTRN><TRNTYPE>DEBIT<DTPOSTED>20261210<TRNAMT>-1234.56<NAME>Aluguel dezembro
        </BANKTRANLIST></STMTRS></STMTTRNRS></BANKMSGSRSV1></OFX>
        """;

    public static StatementImportService Service(AppDbContext db, IAiProvider? ia = null, IOcrEngine? ocr = null) => new(
        db,
        new AiStatementExtractor(ia ?? new ScriptedAiProvider("{}") { }, new FixedOptionsMonitor<SystemPromptOptions>(TestConfiguration.Read<SystemPromptOptions>(SystemPromptOptions.SectionName))),
        new ExcelReader(),
        new PdfReader(ocr ?? new FakeOcrEngine()),
        ocr ?? new FakeOcrEngine(),
        new FixedClock(),
        NullLogger<StatementImportService>.Instance);
}
