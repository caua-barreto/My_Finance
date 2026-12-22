// =====================================================================
// ERROR RESPONSE (corpo dos erros da API)
//
// CAMADA:    Api (entrada HTTP: recebe, chama o serviço e responde).
// USADO POR: todas as rotas que devolvem { mensagem }
// =====================================================================

using System.Text.Json.Serialization;

namespace MyFinance.Api.Contracts;

/// <summary>Corpo dos erros das rotas de IA: uma mensagem pronta para mostrar na tela.</summary>
public record ErrorResponse(
    [property: JsonPropertyName("mensagem")] string Message);
