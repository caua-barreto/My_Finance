// =====================================================================
// IA SIMULADA
//
// Escreve análises e respostas a partir dos números do contexto, com
// regras simples. Serve para desenhar e testar a experiência antes de
// ligar um modelo de verdade. Funções puras: fáceis de testar.
// =====================================================================

import { normalizar, formatarReais } from '../../transactions/data/transaction-calculations';
import { TotalCategoria } from '../../transactions/models/transaction.model';
import { daquiAMeses } from '../../../core/sample-mode';
import { ContextoFinanceiro, MetaNoContexto, ResumoTransacoes } from './financial-context';
import { Analise, Insight, MetaSugerida, Secao } from '../models/ai.model';
import type { Proposta } from '../../proposals/data/proposals.service';

// ---------- Formatação ----------

const r = formatarReais;

/** 12.345 → '12,3%' (ou '12%' com casas = 0) */
function pct(valor: number, casas = 0): string {
  return `${valor.toLocaleString('pt-BR', { minimumFractionDigits: casas, maximumFractionDigits: casas })}%`;
}

/** ['a', 'b', 'c'] → 'a, b e c' */
const LISTA = new Intl.ListFormat('pt-BR', { style: 'long', type: 'conjunction' });
function juntar(itens: string[]): string {
  return LISTA.format(itens);
}

function variacao(atual: number, anterior: number): number {
  return anterior ? ((atual - anterior) / anterior) * 100 : 0;
}

/** Categorias de gasto que costumam ser fixas: não vale sugerir corte nelas. */
const FIXAS = ['moradia', 'contas', 'saude', 'educacao', 'salario'];

function ehFlexivel(categoria: string): boolean {
  return !FIXAS.includes(normalizar(categoria));
}

/** Categoria que mais cresceu em relação ao período anterior (em R$). */
function maiorAlta(resumo: ResumoTransacoes): { categoria: string; de: number; para: number } | null {
  if (!resumo.anterior) return null;
  const antes = new Map(resumo.anterior.porCategoria.map((c) => [c.categoria, c.valor]));
  let melhor: { categoria: string; de: number; para: number } | null = null;
  for (const c of resumo.porCategoria) {
    const de = antes.get(c.categoria) ?? 0;
    if (c.valor - de > 0 && (!melhor || c.valor - de > melhor.para - melhor.de)) {
      melhor = { categoria: c.categoria, de, para: c.valor };
    }
  }
  return melhor;
}

/** Quanto falta guardar por mês, somando as metas em aberto. */
function necessidadeMensal(metas: MetaNoContexto[]): number {
  return metas
    .filter((m) => m.guardado < m.alvo)
    .reduce((s, m) => s + (m.alvo - m.guardado) / m.mesesRestantes, 0);
}

/** Meta em aberto que pede o maior valor por mês. */
function metaMaisApertada(metas: MetaNoContexto[]): (MetaNoContexto & { porMes: number }) | null {
  const abertas = metas
    .filter((m) => m.guardado < m.alvo)
    .map((m) => ({ ...m, porMes: (m.alvo - m.guardado) / m.mesesRestantes }))
    .sort((a, b) => b.porMes - a.porMes);
  return abertas[0] ?? null;
}

// ---------- Análises por seção ----------

function analisarDespesas(ctx: ContextoFinanceiro): string[] {
  const d = ctx.despesas;
  if (!d || d.quantidade === 0) {
    return [`Não há despesas em ${ctx.periodo}. Adicione um lançamento ou escolha outro período para eu analisar.`];
  }

  const [primeira, segunda] = d.porCategoria;
  const texto = [
    `Em ${ctx.periodo} você gastou **${r(d.total)}** em ${d.quantidade} lançamentos. ` +
      `**${primeira.categoria}** foi o maior peso, com ${pct(primeira.percentual)} do total` +
      (segunda ? `, seguida de ${segunda.categoria} (${pct(segunda.percentual)}).` : '.'),
  ];

  if (d.anterior && d.anterior.total) {
    const v = variacao(d.total, d.anterior.total);
    const alta = maiorAlta(d);
    const parcial = ctx.mesEmAndamento;
    let comparacao = parcial
      ? `O mês ainda está no dia ${parcial.dia} de ${parcial.diasNoMes}, então a comparação é parcial: ` +
        (v >= 0
          ? `você já gastou **${pct(v)} a mais** que no mês anterior inteiro.`
          : `até agora você gastou ${r(d.total)}, contra ${r(d.anterior.total)} no mês anterior inteiro.`)
      : Math.abs(v) < 2
        ? 'Os gastos ficaram praticamente iguais aos do período anterior.'
        : `Comparado ao período anterior, os gastos ${v > 0 ? 'subiram' : 'caíram'} **${pct(Math.abs(v))}** (${r(Math.abs(d.total - d.anterior.total))}).`;
    if (alta && alta.para - alta.de > 20) {
      comparacao += parcial
        ? ` **${alta.categoria}** já passou do mês anterior: ${r(alta.para)} contra ${r(alta.de)}.`
        : ` A maior alta foi em **${alta.categoria}**, que passou de ${r(alta.de)} para ${r(alta.para)}.`;
    }
    texto.push(comparacao);
  }

  const flexivel = d.porCategoria.find((c) => ehFlexivel(c.categoria));
  if (flexivel) {
    texto.push(
      `Se quiser economizar, **${flexivel.categoria}** é o gasto mais fácil de ajustar. ` +
        `Reduzir 20% ali libera cerca de **${r(flexivel.valor * 0.2)}** no período, sem mexer em contas fixas como moradia.`,
    );
  }
  return texto;
}

function analisarReceitas(ctx: ContextoFinanceiro): string[] {
  const rec = ctx.receitas;
  if (!rec || rec.quantidade === 0) {
    return [`Não há receitas registradas em ${ctx.periodo}. Escolha outro período para eu analisar.`];
  }

  const [principal, ...outras] = rec.porCategoria;
  const texto = [
    `Em ${ctx.periodo} entraram **${r(rec.total)}**. ` +
      `**${principal.categoria}** responde por ${pct(principal.percentual)} disso` +
      (principal.percentual > 75
        ? ', então sua renda depende bastante de uma única fonte.'
        : ', e o restante vem de fontes variadas, o que dá mais segurança.'),
  ];

  if (rec.anterior && rec.anterior.total) {
    const v = variacao(rec.total, rec.anterior.total);
    texto.push(
      ctx.mesEmAndamento
        ? `O mês ainda não terminou: até agora entrou ${pct((rec.total / rec.anterior.total) * 100)} do que entrou no mês anterior inteiro.`
        : Math.abs(v) < 2
        ? 'A renda ficou estável em relação ao período anterior.'
        : `Em relação ao período anterior, a renda ${v > 0 ? 'cresceu' : 'diminuiu'} **${pct(Math.abs(v))}**.`,
    );
  }

  const variavel = outras[0];
  if (variavel) {
    texto.push(
      `Entradas extras como **${variavel.categoria}** (${r(variavel.valor)}) são ótimas para acelerar metas: ` +
        'separe uma parte assim que o dinheiro cair, antes que ele se misture com o gasto do mês.',
    );
  }
  return texto;
}

/** Sugestões a partir do "Sobre você" e de lacunas comuns (ex.: sem reserva). */
export function sugerirMetas(ctx: ContextoFinanceiro, hoje = new Date()): MetaSugerida[] {
  const existentes = (ctx.metas ?? []).map((m) => normalizar(m.nome));
  const jaExiste = (termo: string) => existentes.some((n) => n.includes(termo));
  const perfil = normalizar(ctx.perfil ?? '');
  const sugestoes: MetaSugerida[] = [];

  if (!jaExiste('reserva') && !jaExiste('emergencia')) {
    const alvo = Math.round(((ctx.despesaMediaMensal ?? 4000) * 6) / 100) * 100;
    sugestoes.push({
      nome: 'Reserva de emergência',
      alvo,
      prazo: daquiAMeses(12, hoje),
      motivo: 'Seis meses dos seus gastos médios cobrem imprevistos sem precisar de empréstimo.',
    });
  }

  // [padrão no texto, nome, alvo, meses até o prazo, motivo]
  const porPalavra: [RegExp, string, number, number, string][] = [
    [/viag|viaj/, 'Próxima viagem', 8000, 12, 'Você mencionou viajar no Sobre você.'],
    [/casa|apartamento|imovel/, 'Entrada do imóvel', 60000, 48, 'Você mencionou casa própria no Sobre você.'],
    [/filho|bebe|gravid/, 'Chegada do bebê', 15000, 9, 'Você mencionou filhos no Sobre você.'],
    [/carro|moto/, 'Troca de veículo', 40000, 24, 'Você mencionou um veículo no Sobre você.'],
    [/curso|estud|faculdade|mestrado|intercambio/, 'Estudos', 12000, 12, 'Você mencionou estudos no Sobre você.'],
    [/casamento|casar/, 'Casamento', 30000, 18, 'Você mencionou casamento no Sobre você.'],
    [/aposent/, 'Aposentadoria: aporte deste ano', 12000, 12, 'Você mencionou aposentadoria no Sobre você.'],
  ];
  for (const [padrao, nome, alvo, meses, motivo] of porPalavra) {
    // o mesmo padrão vale para o perfil e para as metas que já existem
    if (padrao.test(perfil) && !existentes.some((n) => padrao.test(n))) {
      sugestoes.push({ nome, alvo, prazo: daquiAMeses(meses, hoje), motivo });
    }
  }

  if (sugestoes.length < 2 && !jaExiste('anuais')) {
    sugestoes.push({
      nome: 'Gastos anuais (IPVA, IPTU, material escolar)',
      alvo: 4000,
      prazo: daquiAMeses(10, hoje),
      motivo: 'Separar um pouco por mês evita o aperto do começo do ano.',
    });
  }

  return sugestoes.slice(0, 3);
}

function analisarMetas(ctx: ContextoFinanceiro): string[] {
  const metas = ctx.metas ?? [];
  const texto = [
    ctx.perfil?.trim()
      ? 'Levei em conta o que você escreveu em **Sobre você** para pensar nas suas metas.'
      : 'Você ainda não escreveu nada em **Sobre você**. Contar seu momento de vida e seus planos me ajuda a sugerir metas que façam sentido.',
  ];

  if (!metas.length) {
    texto.push('Você ainda não tem metas. Comece pelas sugestões abaixo ou crie a sua.');
    return texto;
  }

  const guardado = metas.reduce((s, m) => s + m.guardado, 0);
  const alvo = metas.reduce((s, m) => s + m.alvo, 0);
  const precisa = necessidadeMensal(metas);
  let ritmo = `Você já juntou **${r(guardado)}** de ${r(alvo)} (${pct((guardado / alvo) * 100)}).`;
  if (precisa > 0) {
    ritmo += ` Para cumprir todas no prazo, precisa guardar cerca de **${r(precisa)} por mês**.`;
    if (ctx.sobraMediaMensal !== undefined) {
      ritmo +=
        ctx.sobraMediaMensal >= precisa
          ? ` Nos últimos meses sobraram em média ${r(ctx.sobraMediaMensal)}, então o plano cabe no seu orçamento.`
          : ` Nos últimos meses sobraram em média ${r(ctx.sobraMediaMensal)}, menos que o necessário: vale alongar algum prazo.`;
    }
  }
  texto.push(ritmo);

  const apertada = metaMaisApertada(metas);
  if (apertada) {
    texto.push(
      `A meta que mais pesa no mês é **${apertada.nome}**: faltam ${r(apertada.alvo - apertada.guardado)} ` +
        `em ${apertada.mesesRestantes} ${apertada.mesesRestantes === 1 ? 'mês' : 'meses'}, ou ${r(apertada.porMes)} por mês.`,
    );
  }
  return texto;
}

function analisarInvestimentos(ctx: ContextoFinanceiro): string[] {
  const c = ctx.carteira;
  if (!c || !c.ativos.length) return ['Você ainda não tem investimentos cadastrados.'];

  const [maior, ...demais] = c.classes;
  const melhor = [...c.ativos].sort((a, b) => b.rendimento - a.rendimento)[0];
  const negativos = c.ativos.filter((a) => a.rendimento < 0);
  const internacional = c.classes.find((k) => k.classe === 'Internacional');

  const texto = [
    `Sua carteira vale **${r(c.patrimonio)}** e rendeu **${pct(c.rentabilidade, 1)}** sobre os ${r(c.investido)} aplicados.`,
    `**${maior.classe}** concentra ${pct(maior.percentual)} do patrimônio` +
      (maior.percentual > 55 ? ', uma carteira mais conservadora' : '') +
      (ctx.indicadores?.selic != null && maior.classe === 'Renda fixa'
        ? `. Com a Selic em ${pct(ctx.indicadores.selic, 2)}, isso tem rendido bem sem muito risco.`
        : '.') +
      (demais.length ? ` O restante está dividido entre ${juntar(demais.map((k) => k.classe.toLowerCase()))}.` : ''),
    `O destaque é **${melhor.nome}**, com ${pct(melhor.rendimento, 1)}.` +
      (negativos.length
        ? ` ${juntar(negativos.map((a) => a.nome))} ${negativos.length === 1 ? 'está' : 'estão'} no negativo: ` +
          'vale entender se é oscilação normal ou se o motivo da compra mudou.'
        : ' Nenhum ativo está no negativo.'),
  ];

  if (!internacional || internacional.percentual < 15) {
    texto.push(
      `Só ${pct(internacional?.percentual ?? 0)} está fora do Brasil. Uma fatia internacional maior reduz a dependência da economia brasileira.`,
    );
  }
  texto.push('Esta análise é informativa e não substitui a orientação de um profissional certificado.');
  return texto;
}

function analisarResumo(ctx: ContextoFinanceiro): { topicos: string[]; insights: Insight[] } {
  const topicos: string[] = [];
  const insights: Insight[] = [];
  const entrou = ctx.receitas?.total ?? 0;
  const saiu = ctx.despesas?.total ?? 0;
  const sobra = entrou - saiu;
  const taxa = entrou ? (sobra / entrou) * 100 : 0;

  topicos.push(
    entrou || saiu
      ? `${ctx.mesEmAndamento ? `Até o dia ${ctx.mesEmAndamento.dia}, em` : 'Em'} ${ctx.periodo} entraram **${r(entrou)}** e saíram **${r(saiu)}**. ` +
          (sobra >= 0
            ? `Sobraram ${r(sobra)}, ou ${pct(taxa)} da sua renda.`
            : `Faltaram ${r(-sobra)}: os gastos passaram da renda do mês.`)
      : `Ainda não há lançamentos em ${ctx.periodo}.`,
  );

  insights.push(
    taxa >= 20
      ? { tom: 'positivo', titulo: `Você guardou ${pct(taxa)} da renda`, texto: 'Acima dos 20% que costumam ser recomendados.' }
      : { tom: 'alerta', titulo: `Só ${pct(Math.max(taxa, 0))} da renda sobrou`, texto: 'Tente chegar a 20%: veja em Despesas onde ajustar.' },
  );

  if (ctx.despesas?.porCategoria.length) {
    const topo = ctx.despesas.porCategoria[0];
    let frase = `O maior gasto foi **${topo.categoria}** (${r(topo.valor)}).`;
    const alta = maiorAlta(ctx.despesas);
    if (alta && alta.de && alta.para - alta.de > 20) {
      const v = variacao(alta.para, alta.de);
      frase += ctx.mesEmAndamento
        ? ` **${alta.categoria}** já passou do mês passado inteiro, e o mês ainda não acabou.`
        : ` **${alta.categoria}** subiu ${pct(v)} em relação ao mês passado.`;
      insights.push({
        tom: 'alerta',
        titulo: `${alta.categoria} ${ctx.mesEmAndamento ? 'já' : ''} subiu ${pct(v)}`.replace('  ', ' '),
        texto: `De ${r(alta.de)} para ${r(alta.para)}${ctx.mesEmAndamento ? ', com o mês ainda em andamento' : ' no mês'}.`,
      });
    }
    topicos.push(frase);
  }

  if (ctx.metas?.length) {
    const apertada = metaMaisApertada(ctx.metas);
    const guardado = ctx.metas.reduce((s, m) => s + m.guardado, 0);
    const alvo = ctx.metas.reduce((s, m) => s + m.alvo, 0);
    topicos.push(
      `Nas metas, você já tem ${r(guardado)} de ${r(alvo)}.` +
        (apertada ? ` Para manter **${apertada.nome}** no prazo, separe ${r(apertada.porMes)} por mês.` : ''),
    );
    if (apertada) {
      insights.push({ tom: 'dica', titulo: `${r(apertada.porMes)}/mês para ${apertada.nome}`, texto: `Faltam ${apertada.mesesRestantes} meses para o prazo.` });
    }
  }

  if (ctx.carteira) {
    const c = ctx.carteira;
    topicos.push(`Seus investimentos somam ${r(c.patrimonio)} e rendem ${pct(c.rentabilidade, 1)} no total.`);
    const negativos = c.ativos.filter((a) => a.rendimento < 0);
    insights.push(
      negativos.length
        ? { tom: 'dica', titulo: `${negativos.length} ${negativos.length === 1 ? 'ativo' : 'ativos'} no negativo`, texto: `${juntar(negativos.map((a) => a.nome))}. Veja a análise em Investimentos.` }
        : { tom: 'positivo', titulo: `Carteira em ${pct(c.rentabilidade, 1)}`, texto: 'Nenhum ativo no negativo.' },
    );
  }

  return { topicos, insights: insights.slice(0, 4) };
}

/** Gera a análise completa de uma seção. */
export function analisarSimulado(secao: Secao, ctx: ContextoFinanceiro, agora = new Date()): Analise {
  const base: Analise = { topicos: [], geradaEm: agora.toISOString(), insights: [], sugestoesDeMetas: [] };
  switch (secao) {
    case 'despesas':
      return { ...base, topicos: analisarDespesas(ctx) };
    case 'receitas':
      return { ...base, topicos: analisarReceitas(ctx) };
    case 'metas':
      return { ...base, topicos: analisarMetas(ctx), sugestoesDeMetas: sugerirMetas(ctx, agora) };
    case 'investimentos':
      return { ...base, topicos: analisarInvestimentos(ctx) };
    case 'resumo':
      return { ...base, ...analisarResumo(ctx) };
  }
}

// ---------- Chat ----------

function listaCategorias(lista: TotalCategoria[], quantas = 3): string {
  return juntar(lista.slice(0, quantas).map((c) => `${c.categoria} (${r(c.valor)})`));
}

/** Responde uma pergunta com o dado mais relacionado que houver no contexto. */
export function responderSimulado(ctx: ContextoFinanceiro, pergunta: string): string {
  const p = normalizar(pergunta);

  if (/cort|econom|reduz|gast|despes/.test(p) && ctx.despesas?.porCategoria.length) {
    const flexivel = ctx.despesas.porCategoria.find((c) => ehFlexivel(c.categoria));
    return (
      `Seus maiores gastos em ${ctx.periodo} foram ${listaCategorias(ctx.despesas.porCategoria)}. ` +
      (flexivel
        ? `O mais fácil de ajustar é ${flexivel.categoria}: cortar 20% ali economiza cerca de ${r(flexivel.valor * 0.2)}.`
        : 'Quase tudo é gasto fixo; o caminho seria renegociar contratos.')
    );
  }

  if (/meta|guard|poup|objetiv|junt/.test(p) && ctx.metas?.length) {
    const precisa = necessidadeMensal(ctx.metas);
    const apertada = metaMaisApertada(ctx.metas);
    return (
      `Para cumprir todas as metas no prazo, você precisa guardar cerca de ${r(precisa)} por mês.` +
      (apertada ? ` A que mais pesa é ${apertada.nome}, com ${r(apertada.porMes)} por mês.` : '') +
      (ctx.sobraMediaMensal !== undefined ? ` Hoje sobram em média ${r(ctx.sobraMediaMensal)} por mês.` : '')
    );
  }

  if (/invest|acao|acoes|renda fixa|carteira|fii|ativo|rend/.test(p) && ctx.carteira) {
    const c = ctx.carteira;
    return (
      `Sua carteira está dividida assim: ${juntar(c.classes.map((k) => `${k.classe.toLowerCase()} ${pct(k.percentual)}`))}. ` +
      `No total rende ${pct(c.rentabilidade, 1)}. Lembrando: é uma análise informativa, não uma recomendação de investimento.`
    );
  }

  if (/receit|renda|ganh|salari|entr/.test(p) && ctx.receitas?.porCategoria.length) {
    return `Em ${ctx.periodo} sua renda foi de ${r(ctx.receitas.total)}, vinda de ${listaCategorias(ctx.receitas.porCategoria)}.`;
  }

  if (/como foi|resum|saldo|sobr|balanc|mes/.test(p) && (ctx.receitas || ctx.despesas)) {
    const entrou = ctx.receitas?.total ?? 0;
    const saiu = ctx.despesas?.total ?? 0;
    return (
      `Em ${ctx.periodo} entraram ${r(entrou)} e saíram ${r(saiu)}, ` +
      (entrou >= saiu ? `sobrando ${r(entrou - saiu)}.` : `faltando ${r(saiu - entrou)}.`) +
      (ctx.despesas?.porCategoria.length ? ` O maior gasto foi ${ctx.despesas.porCategoria[0].categoria}.` : '')
    );
  }

  if (/selic|dolar|ipca|infla|igp|juro/.test(p) && ctx.indicadores) {
    const i = ctx.indicadores;
    const partes = [
      i.selic !== null ? `a Selic está em ${pct(i.selic, 2)}` : null,
      i.ipca !== null ? `o IPCA de 12 meses em ${pct(i.ipca, 2)}` : null,
      i.igpm !== null ? `o IGP-M de 12 meses em ${pct(i.igpm, 2)}` : null,
      i.dolar !== null ? `o dólar em ${r(i.dolar)}` : null,
    ].filter((p): p is string => p !== null);
    if (partes.length) return `Hoje ${juntar(partes)}.`;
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

const VERBO_DESPESA = 'gastei|paguei|comprei';
const VERBO_RECEITA = 'recebi|ganhei|entrou|entraram';
const LANCAMENTO = new RegExp(
  `\\b(${VERBO_DESPESA}|${VERBO_RECEITA})\\s+(?:r\\$\\s*)?(\\d+(?:[.,]\\d+)*)\\s*(?:reais|real|conto)?\\s*(?:no|na|nos|nas|de|do|da|em|com|pelo|pela)?\\s*(.*)`,
  'i',
);
// As regras olham o texto normalizado (minúsculo, sem acento).
const CATEGORIA_POR_PALAVRA: [RegExp, string][] = [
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
function valorFalado(texto: string): number {
  const limpo = texto.includes(',') ? texto.replace(/\./g, '').replace(',', '.') : /\.\d{3}$/.test(texto) ? texto.replace(/\./g, '') : texto;
  return Number(limpo);
}

function dataFalada(texto: string, hoje: Date): string {
  const d = new Date(hoje.getFullYear(), hoje.getMonth(), hoje.getDate());
  const dia = texto.match(/\bdia (\d{1,2})\b/);
  if (/\banteontem\b/.test(texto)) d.setDate(d.getDate() - 2);
  else if (/\bontem\b/.test(texto)) d.setDate(d.getDate() - 1);
  else if (dia) {
    d.setDate(Number(dia[1]));
    if (d > hoje) d.setMonth(d.getMonth() - 1);
  }
  const iso = (n: number) => String(n).padStart(2, '0');
  return `${d.getFullYear()}-${iso(d.getMonth() + 1)}-${iso(d.getDate())}T12:00:00`;
}

/** Lê frases de lançamento e devolve propostas de criação (sem gravar). */
export function proporLancamentosSimulados(pergunta: string, hoje = new Date()): Proposta[] {
  // A descrição sai do texto original, com os acentos e maiúsculas que a pessoa usou.
  const partes = pergunta.split(new RegExp(`\\s*(?:,|;|\\be\\b)\\s*(?=${VERBO_DESPESA}|${VERBO_RECEITA})`, 'i'));
  const propostas: Proposta[] = [];
  for (const parte of partes) {
    const m = parte.match(LANCAMENTO);
    if (!m) continue;
    const valor = valorFalado(m[2]);
    if (!(valor > 0)) continue;
    const receita = new RegExp(`^(${VERBO_RECEITA})$`, 'i').test(m[1]);
    const resto = m[3]
      .replace(/\b(hoje|ontem|anteontem|dia \d{1,2})\b/gi, '')
      .replace(/[.!?]+\s*$/, '')
      .replace(/\s+/g, ' ')
      .trim();
    const descricao = !resto
      ? receita ? 'Receita' : 'Despesa'
      : /^\p{Ll}\p{Ll}/u.test(resto) ? resto[0].toUpperCase() + resto.slice(1) : resto;
    const categoria =
      CATEGORIA_POR_PALAVRA.find(([padrao]) => padrao.test(normalizar(resto)))?.[1] ?? (receita ? 'Outras receitas' : 'Outros');
    propostas.push({
      acao: 'criar',
      entidade: 'transacao',
      transacao: { descricao, valor, data: dataFalada(normalizar(parte), hoje), tipo: receita ? 1 : 2, categoria },
      motivo: `Você disse: "${parte.trim()}"`,
      origem: 'chat',
    });
  }
  return propostas;
}

/** Resposta completa do chat simulado: texto e, se houver, cartões para confirmar. */
export function conversarSimulado(ctx: ContextoFinanceiro, pergunta: string, hoje = new Date()): { texto: string; propostas: Proposta[] } {
  const propostas = proporLancamentosSimulados(pergunta, hoje);
  if (!propostas.length) return { texto: responderSimulado(ctx, pergunta), propostas };
  const n = propostas.length;
  return {
    texto: `Preparei ${n === 1 ? 'o lançamento' : `${n} lançamentos`} abaixo. Confira e confirme; nada é gravado antes disso.`,
    propostas,
  };
}

