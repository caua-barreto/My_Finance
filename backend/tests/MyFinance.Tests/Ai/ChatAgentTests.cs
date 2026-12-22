// =====================================================================
// CHAT AGENT TESTS (conversa, ferramentas e propostas)
// =====================================================================

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using MyFinance.Application.Ai;
using MyFinance.Application.Ai.Chat;
using MyFinance.Application.Ai.Dtos;
using MyFinance.Application.Ai.Options;
using MyFinance.Application.Ai.Prompts;
using MyFinance.Application.Proposals.Dtos;
using MyFinance.Domain.Transactions;
using MyFinance.Infrastructure.Data;
using MyFinance.Tests.Support;

namespace MyFinance.Tests.Ai;

public class ChatAgentTests
{
    private static ChatAgent Create(AppDbContext db, IAiProvider provider)
    {
        var prompts = new FixedOptionsMonitor<SystemPromptOptions>(TestConfiguration.Read<SystemPromptOptions>(SystemPromptOptions.SectionName));
        return new ChatAgent(new ChatToolExecutor(db), provider, new SpecialistPrompts(prompts), prompts,
            new FixedOptionsMonitor<ChatOptions>(TestConfiguration.Read<ChatOptions>(ChatOptions.SectionName)),
            new FixedClock(), NullLogger<ChatAgent>.Instance);
    }

    private static ToolCall[] Calls(params (string Name, string Args)[] calls) =>
        calls.Select((c, i) => new ToolCall($"c{i}", c.Name, c.Args)).ToArray();

    [Fact]
    public async Task Chat_sends_the_history_and_the_question()
    {
        await using var db = await TestDatabase.CreateAsync();
        var provider = new ScriptedAiProvider(" resposta ");

        var r = await Create(db, provider).ReplyAsync("despesas", new("dez/26"),
            [new ChatMessage("voce", "Oi", null), new ChatMessage("ia", "Olá!", null)], " Onde cortar? ", default);

        Assert.Equal("resposta", r.Text);
        var sent = provider.Received.Single();
        Assert.Equal(["system", "user", "assistant", "user", "assistant", "user"], sent.Select(m => m.Role));
        Assert.Equal("Onde cortar?", sent[^1].Content);
    }

    [Fact]
    public async Task Chat_reply_has_no_dash_and_no_loose_bold()
    {
        await using var db = await TestDatabase.CreateAsync();
        var r = await Create(db, new ScriptedAiProvider("Você gastou **R$ 50 — mais que o normal."))
            .ReplyAsync("despesas", new("dez/26"), [], "Quanto gastei?", default);

        Assert.Equal("Você gastou R$ 50, mais que o normal.", r.Text);
    }

    [Fact]
    public async Task Searches_the_database_proposes_and_saves_nothing()
    {
        await using var db = await TestDatabase.CreateAsync();
        var ifood = TestDatabase.Transaction("IFOOD *Restaurante", 45, new DateTime(2026, 12, 18), "Alimentação fora");
        db.Transactions.Add(ifood);
        await db.SaveChangesAsync();
        var provider = new ScriptedAiProvider(
            Calls(("buscar_transacoes", """{"texto":"ifood"}""")),
            Calls(("propor_correcao", $$"""{"entidade":"transacao","id":{{ifood.Id}},"valor":54}"""),
                   ("propor_lancamento", """{"descricao":"Padaria","valor":12,"data":"2026-12-19","tipo":"despesa","categoria":"Alimentação fora"}""")),
            "Preparei a correção e o novo lançamento.");

        var r = await Create(db, provider).ReplyAsync("despesas", new("dez/26"), [], "o ifood foi 54 e gastei 12 na padaria hoje", default);

        Assert.Equal(2, r.Proposals.Count);
        Assert.Equal((ProposalActions.Update, ifood.Id, 54m), (r.Proposals[0].Action, r.Proposals[0].Id!.Value, r.Proposals[0].Transaction!.Amount!.Value));
        Assert.Contains("Hoje: IFOOD *Restaurante", r.Proposals[0].Reason);
        Assert.Equal("chat", r.Proposals[1].Source);
        Assert.Equal(45m, (await db.Transactions.AsNoTracking().SingleAsync()).Amount);   // banco intacto

        var searchResult = provider.Received[1].Last();
        Assert.Equal(("tool", "c0"), (searchResult.Role, searchResult.ToolCallId));
        Assert.Contains("IFOOD *Restaurante", searchResult.Content);
    }

    [Fact]
    public async Task Errors_go_back_to_the_model_without_creating_a_proposal()
    {
        await using var db = await TestDatabase.CreateAsync();
        var provider = new ScriptedAiProvider(
            Calls(("propor_lancamento", """{"descricao":"Algo","valor":10}"""),
                   ("propor_exclusao", """{"entidade":"transacao","id":999}"""),
                   ("propor_lancamento", """{"descricao":"Viagem","valor":10,"data":"2027-01-10","tipo":"despesa","categoria":"Viagem"}"""),
                   ("apagar_tudo", "{}")),
            "Qual foi a data e a categoria?");

        var r = await Create(db, provider).ReplyAsync("despesas", new("dez/26"), [], "gastei 10", default);

        Assert.Empty(r.Proposals);
        var errors = provider.Received[1].Where(m => m.Role == "tool").Select(m => m.Content).ToList();
        Assert.Equal(4, errors.Count);
        Assert.All(errors, e => Assert.Contains("erro", e));
    }

    [Fact]
    public async Task Stops_after_four_rounds_and_answers_in_text()
    {
        await using var db = await TestDatabase.CreateAsync();
        var endless = Calls(("listar_investimentos", "{}"));
        var provider = new ScriptedAiProvider(endless, endless, endless, "Resposta final");

        var r = await Create(db, provider).ReplyAsync("investimentos", new("dez/26"), [], "lista", default);

        Assert.Equal("Resposta final", r.Text);
        Assert.Equal(ChatAgent.MaxRounds - 1, provider.ToolRounds);
        Assert.DoesNotContain(provider.Received.Last(), m => m.Role == "tool" || m.ToolCalls is not null);
    }
}
