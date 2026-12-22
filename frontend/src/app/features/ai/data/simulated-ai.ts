// =====================================================================
// SIMULATED AI (IA simulada)
//
// O QUE FAZ: escreve análises e respostas a partir dos números do contexto,
//            com regras simples. Serve para desenhar e testar a experiência
//            sem ligar um modelo de verdade.
// USADO POR: analyst.service, quando USE_SIMULATED_AI está ligado
//
// PARTES DO ARQUIVO:
//   simulateAnalysis         → a análise de cada aba
//   simulateAnswer           → resposta a uma pergunta do chat
//   simulateEntryProposals   → "gastei 45 no ifood" vira cartão
//   simulateChat             → junta os dois últimos
//
// Funções puras: fáceis de testar.
// =====================================================================

import { formatCurrency } from '../../../shared/currency.utils';
import { monthKeyFromNow } from '../../../shared/date.utils';
import { normalizeText } from '../../../shared/text.utils';
import { Proposal, PROPOSAL_ACTION, PROPOSAL_ENTITY } from '../../proposals/models/proposal.model';
import { CategoryTotal } from '../../transactions/models/transaction.model';
import { FinancialAnalysis, Insight, INSIGHT_TONE, Section, SuggestedGoal } from '../models/analysis.model';
import { FinancialContext, GoalContext, TransactionSummary } from '../models/financial-context.model';

// ---------- Formatação ----------

const money = formatCurrency;

/** 12.345 → '12,3%' (ou '12%' com decimals = 0) */
function percent(value: number, decimals = 0): string {
  return `${value.toLocaleString('pt-BR', { minimumFractionDigits: decimals, maximumFractionDigits: decimals })}%`;
}

/** ['a', 'b', 'c'] → 'a, b e c' */
const LIST_FORMAT = new Intl.ListFormat('pt-BR', { style: 'long', type: 'conjunction' });
function joinList(items: string[]): string {
  return LIST_FORMAT.format(items);
}

function percentChange(current: number, previous: number): number {
  return previous ? ((current - previous) / previous) * 100 : 0;
}

/** Categorias de gasto que costumam ser fixas: não vale sugerir corte nelas. */
const FIXED_CATEGORIES = ['moradia', 'contas', 'saude', 'educacao', 'salario'];

function isFlexible(category: string): boolean {
  return !FIXED_CATEGORIES.includes(normalizeText(category));
}

/** Categoria que mais cresceu em relação ao período anterior (em R$). */
function largestIncrease(summary: TransactionSummary): { category: string; from: number; to: number } | null {
  if (!summary.previous) return null;
  const before = new Map(summary.previous.byCategory.map((c) => [c.category, c.amount]));
  let best: { category: string; from: number; to: number } | null = null;
  for (const c of summary.byCategory) {
    const from = before.get(c.category) ?? 0;
    if (c.amount - from > 0 && (!best || c.amount - from > best.to - best.from)) {
      best = { category: c.category, from, to: c.amount };
    }
  }
  return best;
}

/** Quanto falta guardar por mês, somando as metas em aberto. */
function monthlyNeed(goals: GoalContext[]): number {
  return goals
    .filter((m) => m.saved < m.target)
    .reduce((s, m) => s + (m.target - m.saved) / m.monthsLeft, 0);
}

/** Meta em aberto que pede o maior valor por mês. */
function tightestGoal(goals: GoalContext[]): (GoalContext & { perMonth: number }) | null {
  const openGoals = goals
    .filter((m) => m.saved < m.target)
    .map((m) => ({ ...m, perMonth: (m.target - m.saved) / m.monthsLeft }))
    .sort((a, b) => b.perMonth - a.perMonth);
  return openGoals[0] ?? null;
}

// ---------- Análises por seção ----------

function analyzeExpenses(ctx: FinancialContext): string[] {
  const d = ctx.expenses;
  if (!d || d.count === 0) {
    return [`Não há despesas em ${ctx.period}. Adicione um lançamento ou escolha outro período para eu analisar.`];
  }

  const [first, second] = d.byCategory;
  const text = [
    `Em ${ctx.period} você gastou **${money(d.total)}** em ${d.count} lançamentos. ` +
      `**${first.category}** foi o maior peso, com ${percent(first.percentage)} do total` +
      (second ? `, seguida de ${second.category} (${percent(second.percentage)}).` : '.'),
  ];

  if (d.previous && d.previous.total) {
    const v = percentChange(d.total, d.previous.total);
    const increase = largestIncrease(d);
    const partial = ctx.monthInProgress;
    let comparison = partial
      ? `O mês ainda está no dia ${partial.day} de ${partial.daysInMonth}, então a comparação é parcial: ` +
        (v >= 0
          ? `você já gastou **${percent(v)} a mais** que no mês anterior inteiro.`
          : `até agora você gastou ${money(d.total)}, contra ${money(d.previous.total)} no mês anterior inteiro.`)
      : Math.abs(v) < 2
        ? 'Os gastos ficaram praticamente iguais aos do período anterior.'
        : `Comparado ao período anterior, os gastos ${v > 0 ? 'subiram' : 'caíram'} **${percent(Math.abs(v))}** (${money(Math.abs(d.total - d.previous.total))}).`;
    if (increase && increase.to - increase.from > 20) {
      comparison += partial
        ? ` **${increase.category}** já passou do mês anterior: ${money(increase.to)} contra ${money(increase.from)}.`
        : ` A maior alta foi em **${increase.category}**, que passou de ${money(increase.from)} para ${money(increase.to)}.`;
    }
    text.push(comparison);
  }

  const flexible = d.byCategory.find((c) => isFlexible(c.category));
  if (flexible) {
    text.push(
      `Se quiser economizar, **${flexible.category}** é o gasto mais fácil de ajustar. ` +
        `Reduzir 20% ali libera cerca de **${money(flexible.amount * 0.2)}** no período, sem mexer em contas fixas como moradia.`,
    );
  }
  return text;
}

function analyzeIncome(ctx: FinancialContext): string[] {
  const summary = ctx.income;
  if (!summary || summary.count === 0) {
    return [`Não há receitas registradas em ${ctx.period}. Escolha outro período para eu analisar.`];
  }

  const [main, ...others] = summary.byCategory;
  const text = [
    `Em ${ctx.period} entraram **${money(summary.total)}**. ` +
      `**${main.category}** responde por ${percent(main.percentage)} disso` +
      (main.percentage > 75
        ? ', então sua renda depende bastante de uma única fonte.'
        : ', e o restante vem de fontes variadas, o que dá mais segurança.'),
  ];

  if (summary.previous && summary.previous.total) {
    const v = percentChange(summary.total, summary.previous.total);
    text.push(
      ctx.monthInProgress
        ? `O mês ainda não terminou: até agora entrou ${percent((summary.total / summary.previous.total) * 100)} do que entrou no mês anterior inteiro.`
        : Math.abs(v) < 2
        ? 'A renda ficou estável em relação ao período anterior.'
        : `Em relação ao período anterior, a renda ${v > 0 ? 'cresceu' : 'diminuiu'} **${percent(Math.abs(v))}**.`,
    );
  }

  const extra = others[0];
  if (extra) {
    text.push(
      `Entradas extras como **${extra.category}** (${money(extra.amount)}) são ótimas para acelerar metas: ` +
        'separe uma parte assim que o dinheiro cair, antes que ele se misture com o gasto do mês.',
    );
  }
  return text;
}

/** Sugestões a partir do "Sobre você" e de lacunas comuns (ex.: sem reserva). */
export function suggestGoals(ctx: FinancialContext, today = new Date()): SuggestedGoal[] {
  const existing = (ctx.goals ?? []).map((m) => normalizeText(m.name));
  const exists = (term: string) => existing.some((n) => n.includes(term));
  const profile = normalizeText(ctx.profile ?? '');
  const suggestions: SuggestedGoal[] = [];

  if (!exists('reserva') && !exists('emergencia')) {
    const target = Math.round(((ctx.averageMonthlyExpenses ?? 4000) * 6) / 100) * 100;
    suggestions.push({
      name: 'Reserva de emergência',
      target,
      deadline: monthKeyFromNow(12, today),
      reason: 'Seis meses dos seus gastos médios cobrem imprevistos sem precisar de empréstimo.',
    });
  }

  // [padrão no texto, nome, alvo, meses até o prazo, motivo]
  const byKeyword: [RegExp, string, number, number, string][] = [
    [/viag|viaj/, 'Próxima viagem', 8000, 12, 'Você mencionou viajar no Sobre você.'],
    [/casa|apartamento|imovel/, 'Entrada do imóvel', 60000, 48, 'Você mencionou casa própria no Sobre você.'],
    [/filho|bebe|gravid/, 'Chegada do bebê', 15000, 9, 'Você mencionou filhos no Sobre você.'],
    [/carro|moto/, 'Troca de veículo', 40000, 24, 'Você mencionou um veículo no Sobre você.'],
    [/curso|estud|faculdade|mestrado|intercambio/, 'Estudos', 12000, 12, 'Você mencionou estudos no Sobre você.'],
    [/casamento|casar/, 'Casamento', 30000, 18, 'Você mencionou casamento no Sobre você.'],
    [/aposent/, 'Aposentadoria: aporte deste ano', 12000, 12, 'Você mencionou aposentadoria no Sobre você.'],
  ];
  for (const [pattern, name, target, months, reason] of byKeyword) {
    // o mesmo padrão vale para o perfil e para as metas que já existem
    if (pattern.test(profile) && !existing.some((n) => pattern.test(n))) {
      suggestions.push({ name, target, deadline: monthKeyFromNow(months, today), reason });
    }
  }

  if (suggestions.length < 2 && !exists('anuais')) {
    suggestions.push({
      name: 'Gastos anuais (IPVA, IPTU, material escolar)',
      target: 4000,
      deadline: monthKeyFromNow(10, today),
      reason: 'Separar um pouco por mês evita o aperto do começo do ano.',
    });
  }

  return suggestions.slice(0, 3);
}

function analyzeGoals(ctx: FinancialContext): string[] {
  const goals = ctx.goals ?? [];
  const text = [
    ctx.profile?.trim()
      ? 'Levei em conta o que você escreveu em **Sobre você** para pensar nas suas metas.'
      : 'Você ainda não escreveu nada em **Sobre você**. Contar seu momento de vida e seus planos me ajuda a sugerir metas que façam sentido.',
  ];

  if (!goals.length) {
    text.push('Você ainda não tem metas. Comece pelas sugestões abaixo ou crie a sua.');
    return text;
  }

  const saved = goals.reduce((s, m) => s + m.saved, 0);
  const target = goals.reduce((s, m) => s + m.target, 0);
  const needed = monthlyNeed(goals);
  let pace = `Você já juntou **${money(saved)}** de ${money(target)} (${percent((saved / target) * 100)}).`;
  if (needed > 0) {
    pace += ` Para cumprir todas no prazo, precisa guardar cerca de **${money(needed)} por mês**.`;
    if (ctx.averageMonthlySurplus !== undefined) {
      pace +=
        ctx.averageMonthlySurplus >= needed
          ? ` Nos últimos meses sobraram em média ${money(ctx.averageMonthlySurplus)}, então o plano cabe no seu orçamento.`
          : ` Nos últimos meses sobraram em média ${money(ctx.averageMonthlySurplus)}, menos que o necessário: vale alongar algum prazo.`;
    }
  }
  text.push(pace);

  const tightest = tightestGoal(goals);
  if (tightest) {
    text.push(
      `A meta que mais pesa no mês é **${tightest.name}**: faltam ${money(tightest.target - tightest.saved)} ` +
        `em ${tightest.monthsLeft} ${tightest.monthsLeft === 1 ? 'mês' : 'meses'}, ou ${money(tightest.perMonth)} por mês.`,
    );
  }
  return text;
}

function analyzeInvestments(ctx: FinancialContext): string[] {
  const c = ctx.portfolio;
  if (!c || !c.assets.length) return ['Você ainda não tem investimentos cadastrados.'];

  const [largest, ...others] = c.classes;
  const best = [...c.assets].sort((a, b) => b.returnPercentage - a.returnPercentage)[0];
  const negatives = c.assets.filter((a) => a.returnPercentage < 0);
  const international = c.classes.find((k) => k.assetClass === 'Internacional');

  const text = [
    `Sua carteira vale **${money(c.netWorth)}** e rendeu **${percent(c.returnPercentage, 1)}** sobre os ${money(c.invested)} aplicados.`,
    `**${largest.assetClass}** concentra ${percent(largest.percentage)} do patrimônio` +
      (largest.percentage > 55 ? ', uma carteira mais conservadora' : '') +
      (ctx.indicators?.selic != null && largest.assetClass === 'Renda fixa'
        ? `. Com a Selic em ${percent(ctx.indicators.selic, 2)}, isso tem rendido bem sem muito risco.`
        : '.') +
      (others.length ? ` O restante está dividido entre ${joinList(others.map((k) => k.assetClass.toLowerCase()))}.` : ''),
    `O destaque é **${best.name}**, com ${percent(best.returnPercentage, 1)}.` +
      (negatives.length
        ? ` ${joinList(negatives.map((a) => a.name))} ${negatives.length === 1 ? 'está' : 'estão'} no negativo: ` +
          'vale entender se é oscilação normal ou se o motivo da compra mudou.'
        : ' Nenhum ativo está no negativo.'),
  ];

  if (!international || international.percentage < 15) {
    text.push(
      `Só ${percent(international?.percentage ?? 0)} está fora do Brasil. Uma fatia internacional maior reduz a dependência da economia brasileira.`,
    );
  }
  text.push('Esta análise é informativa e não substitui a orientação de um profissional certificado.');
  return text;
}

function analyzeOverview(ctx: FinancialContext): { topics: string[]; insights: Insight[] } {
  const topics: string[] = [];
  const insights: Insight[] = [];
  const incomeTotal = ctx.income?.total ?? 0;
  const expensesTotal = ctx.expenses?.total ?? 0;
  const surplus = incomeTotal - expensesTotal;
  const savingsRate = incomeTotal ? (surplus / incomeTotal) * 100 : 0;

  topics.push(
    incomeTotal || expensesTotal
      ? `${ctx.monthInProgress ? `Até o dia ${ctx.monthInProgress.day}, em` : 'Em'} ${ctx.period} entraram **${money(incomeTotal)}** e saíram **${money(expensesTotal)}**. ` +
          (surplus >= 0
            ? `Sobraram ${money(surplus)}, ou ${percent(savingsRate)} da sua renda.`
            : `Faltaram ${money(-surplus)}: os gastos passaram da renda do mês.`)
      : `Ainda não há lançamentos em ${ctx.period}.`,
  );

  insights.push(
    savingsRate >= 20
      ? { tone: INSIGHT_TONE.positive, title: `Você guardou ${percent(savingsRate)} da renda`, text: 'Acima dos 20% que costumam ser recomendados.' }
      : { tone: INSIGHT_TONE.warning, title: `Só ${percent(Math.max(savingsRate, 0))} da renda sobrou`, text: 'Tente chegar a 20%: veja em Despesas onde ajustar.' },
  );

  if (ctx.expenses?.byCategory.length) {
    const topCategory = ctx.expenses.byCategory[0];
    let sentence = `O maior gasto foi **${topCategory.category}** (${money(topCategory.amount)}).`;
    const increase = largestIncrease(ctx.expenses);
    if (increase && increase.from && increase.to - increase.from > 20) {
      const v = percentChange(increase.to, increase.from);
      sentence += ctx.monthInProgress
        ? ` **${increase.category}** já passou do mês passado inteiro, e o mês ainda não acabou.`
        : ` **${increase.category}** subiu ${percent(v)} em relação ao mês passado.`;
      insights.push({
        tone: INSIGHT_TONE.warning,
        title: `${increase.category} ${ctx.monthInProgress ? 'já' : ''} subiu ${percent(v)}`.replace('  ', ' '),
        text: `De ${money(increase.from)} para ${money(increase.to)}${ctx.monthInProgress ? ', com o mês ainda em andamento' : ' no mês'}.`,
      });
    }
    topics.push(sentence);
  }

  if (ctx.goals?.length) {
    const tightest = tightestGoal(ctx.goals);
    const saved = ctx.goals.reduce((s, m) => s + m.saved, 0);
    const target = ctx.goals.reduce((s, m) => s + m.target, 0);
    topics.push(
      `Nas metas, você já tem ${money(saved)} de ${money(target)}.` +
        (tightest ? ` Para manter **${tightest.name}** no prazo, separe ${money(tightest.perMonth)} por mês.` : ''),
    );
    if (tightest) {
      insights.push({ tone: INSIGHT_TONE.tip, title: `${money(tightest.perMonth)}/mês para ${tightest.name}`, text: `Faltam ${tightest.monthsLeft} meses para o prazo.` });
    }
  }

  if (ctx.portfolio) {
    const c = ctx.portfolio;
    topics.push(`Seus investimentos somam ${money(c.netWorth)} e rendem ${percent(c.returnPercentage, 1)} no total.`);
    const negatives = c.assets.filter((a) => a.returnPercentage < 0);
    insights.push(
      negatives.length
        ? { tone: INSIGHT_TONE.tip, title: `${negatives.length} ${negatives.length === 1 ? 'ativo' : 'ativos'} no negativo`, text: `${joinList(negatives.map((a) => a.name))}. Veja a análise em Investimentos.` }
        : { tone: INSIGHT_TONE.positive, title: `Carteira em ${percent(c.returnPercentage, 1)}`, text: 'Nenhum ativo no negativo.' },
    );
  }

  return { topics, insights: insights.slice(0, 4) };
}

/** Gera a análise completa de uma seção. */
export function simulateAnalysis(section: Section, ctx: FinancialContext, now = new Date()): FinancialAnalysis {
  const base: FinancialAnalysis = { topics: [], generatedAt: now.toISOString(), insights: [], suggestedGoals: [] };
  switch (section) {
    case 'despesas':
      return { ...base, topics: analyzeExpenses(ctx) };
    case 'receitas':
      return { ...base, topics: analyzeIncome(ctx) };
    case 'metas':
      return { ...base, topics: analyzeGoals(ctx), suggestedGoals: suggestGoals(ctx, now) };
    case 'investimentos':
      return { ...base, topics: analyzeInvestments(ctx) };
    case 'resumo':
      return { ...base, ...analyzeOverview(ctx) };
  }
}

// ---------- Chat ----------

function listCategories(list: CategoryTotal[], howMany = 3): string {
  return joinList(list.slice(0, howMany).map((c) => `${c.category} (${money(c.amount)})`));
}

/** Responde uma pergunta com o dado mais relacionado que houver no contexto. */
export function simulateAnswer(ctx: FinancialContext, question: string): string {
  const p = normalizeText(question);

  if (/cort|econom|reduz|gast|despes/.test(p) && ctx.expenses?.byCategory.length) {
    const flexible = ctx.expenses.byCategory.find((c) => isFlexible(c.category));
    return (
      `Seus maiores gastos em ${ctx.period} foram ${listCategories(ctx.expenses.byCategory)}. ` +
      (flexible
        ? `O mais fácil de ajustar é ${flexible.category}: cortar 20% ali economiza cerca de ${money(flexible.amount * 0.2)}.`
        : 'Quase tudo é gasto fixo; o caminho seria renegociar contratos.')
    );
  }

  if (/meta|guard|poup|objetiv|junt/.test(p) && ctx.goals?.length) {
    const needed = monthlyNeed(ctx.goals);
    const tightest = tightestGoal(ctx.goals);
    return (
      `Para cumprir todas as metas no prazo, você precisa guardar cerca de ${money(needed)} por mês.` +
      (tightest ? ` A que mais pesa é ${tightest.name}, com ${money(tightest.perMonth)} por mês.` : '') +
      (ctx.averageMonthlySurplus !== undefined ? ` Hoje sobram em média ${money(ctx.averageMonthlySurplus)} por mês.` : '')
    );
  }

  if (/invest|acao|acoes|renda fixa|carteira|fii|ativo|rend/.test(p) && ctx.portfolio) {
    const c = ctx.portfolio;
    return (
      `Sua carteira está dividida assim: ${joinList(c.classes.map((k) => `${k.assetClass.toLowerCase()} ${percent(k.percentage)}`))}. ` +
      `No total rende ${percent(c.returnPercentage, 1)}. Lembrando: é uma análise informativa, não uma recomendação de investimento.`
    );
  }

  if (/receit|renda|ganh|salari|entr/.test(p) && ctx.income?.byCategory.length) {
    return `Em ${ctx.period} sua renda foi de ${money(ctx.income.total)}, vinda de ${listCategories(ctx.income.byCategory)}.`;
  }

  if (/como foi|resum|saldo|sobr|balanc|mes/.test(p) && (ctx.income || ctx.expenses)) {
    const incomeTotal = ctx.income?.total ?? 0;
    const expensesTotal = ctx.expenses?.total ?? 0;
    return (
      `Em ${ctx.period} entraram ${money(incomeTotal)} e saíram ${money(expensesTotal)}, ` +
      (incomeTotal >= expensesTotal ? `sobrando ${money(incomeTotal - expensesTotal)}.` : `faltando ${money(expensesTotal - incomeTotal)}.`) +
      (ctx.expenses?.byCategory.length ? ` O maior gasto foi ${ctx.expenses.byCategory[0].category}.` : '')
    );
  }

  if (/selic|dolar|ipca|infla|igp|juro/.test(p) && ctx.indicators) {
    const i = ctx.indicators;
    const parts = [
      i.selic !== null ? `a Selic está em ${percent(i.selic, 2)}` : null,
      i.ipca !== null ? `o IPCA de 12 meses em ${percent(i.ipca, 2)}` : null,
      i.igpm !== null ? `o IGP-M de 12 meses em ${percent(i.igpm, 2)}` : null,
      i.dollar !== null ? `o dólar em ${money(i.dollar)}` : null,
    ].filter((p): p is string => p !== null);
    if (parts.length) return `Hoje ${joinList(parts)}.`;
  }

  return (
    'Por enquanto respondo em modo simulado, então vou melhor em perguntas diretas sobre gastos, renda, metas e investimentos. ' +
    'Por exemplo: "Onde dá para cortar gastos?" ou "Quanto preciso guardar por mês?"'
  );
}

// ---------- Lançamentos pelo chat (modo simulado) ----------
//
// "gastei 45 no ifood ontem e paguei 23,40 de uber" vira dois cartões de
// despesa, como a IA real faria com a ferramenta propor_lancamento.
// Nada é gravado aqui: o cartão só chama a API quando a pessoa confirma.

const EXPENSE_VERBS = 'gastei|paguei|comprei';
const INCOME_VERBS = 'recebi|ganhei|entrou|entraram';
const ENTRY_PATTERN = new RegExp(
  `\\b(${EXPENSE_VERBS}|${INCOME_VERBS})\\s+(?:r\\$\\s*)?(\\d+(?:[.,]\\d+)*)\\s*(?:reais|real|conto)?\\s*(?:no|na|nos|nas|de|do|da|em|com|pelo|pela)?\\s*(.*)`,
  'i',
);
// As regras olham o texto normalizado (minúsculo, sem acento).
const CATEGORY_BY_KEYWORD: [RegExp, string][] = [
  [/ifood|restaurante|lanche|pizza|padaria|cafe|almoco|jantar|mercado|supermercado|feira|acougue/, 'Alimentação'],
  [/uber|\b99\b|taxi|onibus|metro|gasolina|combustivel|estacionamento|pedagio/, 'Transporte'],
  [/cinema|show|\bbar\b|netflix|spotify|streaming|jogo|viagem|passeio/, 'Lazer'],
  [/farmacia|remedio|medico|consulta|exame|academia|dentista/, 'Saúde'],
  [/aluguel|condominio|\bluz\b|\bagua\b|internet|\bgas\b|telefone|celular/, 'Contas'],
  [/curso|livro|faculdade|escola|mensalidade/, 'Educação'],
  [/salario/, 'Salário'],
  [/freela|freelance|projeto/, 'Freelance'],
  [/dividendo|rendimento|juros/, 'Dividendos'],
];

/** "23,40" → 23.4 · "1.200" → 1200 · "45" → 45 */
function parseSpokenAmount(text: string): number {
  const cleaned = text.includes(',') ? text.replace(/\./g, '').replace(',', '.') : /\.\d{3}$/.test(text) ? text.replace(/\./g, '') : text;
  return Number(cleaned);
}

function parseSpokenDate(text: string, today: Date): string {
  const d = new Date(today.getFullYear(), today.getMonth(), today.getDate());
  const day = text.match(/\bdia (\d{1,2})\b/);
  if (/\banteontem\b/.test(text)) d.setDate(d.getDate() - 2);
  else if (/\bontem\b/.test(text)) d.setDate(d.getDate() - 1);
  else if (day) {
    d.setDate(Number(day[1]));
    if (d > today) d.setMonth(d.getMonth() - 1);
  }
  const pad = (n: number) => String(n).padStart(2, '0');
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}T12:00:00`;
}

/** Lê frases de lançamento e devolve propostas de criação (sem gravar). */
export function simulateEntryProposals(question: string, today = new Date()): Proposal[] {
  // A descrição sai do texto original, com os acentos e maiúsculas que a pessoa usou.
  const parts = question.split(new RegExp(`\\s*(?:,|;|\\be\\b)\\s*(?=${EXPENSE_VERBS}|${INCOME_VERBS})`, 'i'));
  const proposals: Proposal[] = [];
  for (const part of parts) {
    const m = part.match(ENTRY_PATTERN);
    if (!m) continue;
    const amount = parseSpokenAmount(m[2]);
    if (!(amount > 0)) continue;
    const isIncome = new RegExp(`^(${INCOME_VERBS})$`, 'i').test(m[1]);
    const rest = m[3]
      .replace(/\b(hoje|ontem|anteontem|dia \d{1,2})\b/gi, '')
      .replace(/[.!?]+\s*$/, '')
      .replace(/\s+/g, ' ')
      .trim();
    const description = !rest
      ? isIncome ? 'Receita' : 'Despesa'
      : /^\p{Ll}\p{Ll}/u.test(rest) ? rest[0].toUpperCase() + rest.slice(1) : rest;
    const category =
      CATEGORY_BY_KEYWORD.find(([pattern]) => pattern.test(normalizeText(rest)))?.[1] ?? (isIncome ? 'Outras receitas' : 'Outros');
    proposals.push({
      action: PROPOSAL_ACTION.create,
      entity: PROPOSAL_ENTITY.transaction,
      transaction: { description, amount, date: parseSpokenDate(normalizeText(part), today), type: isIncome ? 1 : 2, category },
      reason: `Você disse: "${part.trim()}"`,
      source: 'chat',
    });
  }
  return proposals;
}

/** Resposta completa do chat simulado: texto e, se houver, cartões para confirmar. */
export function simulateChat(ctx: FinancialContext, question: string, today = new Date()): { text: string; proposals: Proposal[] } {
  const proposals = simulateEntryProposals(question, today);
  if (!proposals.length) return { text: simulateAnswer(ctx, question), proposals };
  const n = proposals.length;
  return {
    text: `Preparei ${n === 1 ? 'o lançamento' : `${n} lançamentos`} abaixo. Confira e confirme; nada é gravado antes disso.`,
    proposals,
  };
}

