// =====================================================================
// STATEMENT IMPORT ENDPOINTS (rota de importação de extratos)
//
// CAMADA:    Api (entrada HTTP: recebe, chama o serviço e responde).
//
//   POST /api/importacao   arquivo (multipart) ─► PROPOSTAS, sem gravar nada
//
// A tela mostra a revisão e manda as aceitas para /api/propostas/aplicar.
// =====================================================================

using Microsoft.AspNetCore.Mvc;
using MyFinance.Api.Contracts;
using MyFinance.Application.Ai;
using MyFinance.Application.StatementImport;
using MyFinance.Application.StatementImport.Dtos;

namespace MyFinance.Api.Endpoints;

public static class StatementImportEndpoints
{
    public static void MapStatementImportEndpoints(this WebApplication app)
    {
        app.MapPost("/api/importacao", async ([FromForm(Name = "arquivo")] IFormFile? file, [FromQuery(Name = "aba")] string? tab, StatementImportService service, CancellationToken ct) =>
        {
            if (tab is not (null or "receita" or "despesa"))
                return Results.BadRequest(new ErrorResponse("O parâmetro 'aba' aceita só 'receita' ou 'despesa'."));
            if (file is null || file.Length == 0)
                return Results.BadRequest(new ErrorResponse("Envie um arquivo no campo 'arquivo'."));
            if (file.Length > StatementImportService.MaxFileSize)
                return Results.BadRequest(new ErrorResponse("O arquivo passa de 10 MB."));

            var bytes = new byte[file.Length];
            await using (var stream = file.OpenReadStream())
                await stream.ReadExactlyAsync(bytes, ct);
            try
            {
                return Results.Ok(await service.ImportAsync(file.FileName, bytes, ct, tab));
            }
            catch (InvalidFileException e) { return Results.BadRequest(new ErrorResponse(e.Message)); }
            catch (AiProviderException e) { return Results.Json(new ErrorResponse(e.Message), statusCode: 502); }
        })
        .DisableAntiforgery()
        .WithTags("Importação")
        .WithSummary("Importar extrato")
        .WithDescription(
            "Recebe um arquivo (multipart, campo `arquivo`, até 10 MB) e devolve os lançamentos encontrados como **propostas**, sem gravar nada.\n\n" +
            "- **OFX, CSV e Excel (.xlsx):** lidos inteiros pelo C#, sem IA. Se as colunas do CSV/Excel não forem reconhecidas, só o cabeçalho e 3 linhas vão para a IA.\n" +
            "- **PDF:** o texto de cada página vai para a IA, que devolve os lançamentos.\n" +
            "- **Imagem ou PDF escaneado:** OCR local com Tesseract; só o texto reconhecido vai para a IA.\n\n" +
            "Opcional: `?aba=receita` ou `?aba=despesa`, a aba de onde a importação foi aberta. Numa planilha de coluna única em que todos os valores vêm positivos, " +
            "`receita` mantém tudo como receita; sem o parâmetro (ou `despesa`), tudo vira despesa, como numa fatura de cartão.\n\n" +
            "Cada proposta vem com `duplicada: true` quando já existe um lançamento igual (mesma impressão, ou mesmo valor com até 1 dia de diferença). " +
            "Para gravar, envie as propostas aceitas para `POST /api/propostas/aplicar`.")
        .Accepts<IFormFile>("multipart/form-data")
        .Produces<StatementImportResult>()
        .Produces<ErrorResponse>(StatusCodes.Status400BadRequest)
        .Produces<ErrorResponse>(StatusCodes.Status502BadGateway);
    }
}
