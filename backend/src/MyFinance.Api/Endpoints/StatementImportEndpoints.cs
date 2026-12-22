// =====================================================================
// POST /api/importacao: lê um extrato e devolve PROPOSTAS (nada é gravado).
// A tela mostra a revisão e manda as aceitas para /api/propostas/aplicar.
// =====================================================================

using MyFinance.Api.Contracts;
using MyFinance.Application.Ai;
using MyFinance.Application.StatementImport;
using MyFinance.Application.StatementImport.Dtos;

namespace MyFinance.Api.Endpoints;

public static class ImportacaoEndpoints
{
    public static void MapImportacaoEndpoints(this WebApplication app)
    {
        app.MapPost("/api/importacao", async (IFormFile? arquivo, string? aba, ServicoDeImportacao servico, CancellationToken ct) =>
        {
            if (aba is not (null or "receita" or "despesa"))
                return Results.BadRequest(new ErroDaApi("O parâmetro 'aba' aceita só 'receita' ou 'despesa'."));
            if (arquivo is null || arquivo.Length == 0)
                return Results.BadRequest(new ErroDaApi("Envie um arquivo no campo 'arquivo'."));
            if (arquivo.Length > ServicoDeImportacao.TamanhoMaximo)
                return Results.BadRequest(new ErroDaApi("O arquivo passa de 10 MB."));

            var bytes = new byte[arquivo.Length];
            await using (var stream = arquivo.OpenReadStream())
                await stream.ReadExactlyAsync(bytes, ct);
            try
            {
                return Results.Ok(await servico.ImportarAsync(arquivo.FileName, bytes, ct, aba));
            }
            catch (ArquivoInvalidoException e) { return Results.BadRequest(new ErroDaApi(e.Message)); }
            catch (FalhaDoProvedorException e) { return Results.Json(new ErroDaApi(e.Message), statusCode: 502); }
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
        .Produces<ResultadoDaImportacao>()
        .Produces<ErroDaApi>(StatusCodes.Status400BadRequest)
        .Produces<ErroDaApi>(StatusCodes.Status502BadGateway);
    }
}
