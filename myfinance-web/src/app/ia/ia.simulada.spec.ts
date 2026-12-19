import { Transacao } from '../components/transacoes/transacao.model';
import { ContextoFinanceiro, mediasMensais, mesesAte, resumirTransacoes } from './contexto';
import { segmentar } from './ia.model';
import { analisarSimulado, responderSimulado, sugerirMetas } from './ia.simulada';

const hoje = new Date(2026, 11, 19); // 19/12/2026

function t(id: number, categoria: string, valor: number, data: string, tipo: 1 | 2): Transacao {
  return { id, description: categoria, category: categoria, amount: valor, date: `${data}T12:00:00`, type: tipo };
}

const dezembro = [t(1, 'Moradia', 2000, '2026-12-08', 2), t(2, 'Lazer', 600, '2026-12-10', 2)];
const novembro = [t(3, 'Moradia', 2000, '2026-11-08', 2), t(4, 'Lazer', 200, '2026-11-10', 2)];

describe('contexto', () => {
  it('resume o período e guarda o anterior para comparar', () => {
    const resumo = resumirTransacoes(dezembro, novembro);
    expect(resumo.total).toBe(2600);
    expect(resumo.porCategoria[0].categoria).toBe('Moradia');
    expect(resumo.anterior?.total).toBe(2200);
  });

  it('calcula médias só dos meses fechados', () => {
    const lista = [...novembro, t(5, 'Salário', 5000, '2026-11-05', 1), ...dezembro];
    const medias = mediasMensais(lista, '2026-12', 1);
    expect(medias.sobra).toBe(5000 - 2200);
    expect(medias.despesa).toBe(2200);
  });

  it('conta os meses até o prazo, no mínimo 1', () => {
    expect(mesesAte('2027-06', hoje)).toBe(6);
    expect(mesesAte('2026-12', hoje)).toBe(1);
  });
});

describe('IA simulada', () => {
  const ctx: ContextoFinanceiro = {
    periodo: 'dez/26',
    despesas: resumirTransacoes(dezembro, novembro),
  };

  it('aponta a maior categoria e a maior alta nas despesas', () => {
    const texto = analisarSimulado('despesas', ctx, hoje).paragrafos.join(' ');
    expect(texto).toContain('**Moradia**');
    expect(texto).toContain('A maior alta foi em **Lazer**');
  });

  it('não diz que os gastos "caíram" quando o mês ainda está no meio', () => {
    const parcial = { ...ctx, mesEmAndamento: { dia: 10, diasNoMes: 31 }, despesas: resumirTransacoes([dezembro[1]], novembro) };
    const texto = analisarSimulado('despesas', parcial, hoje).paragrafos.join(' ');
    expect(texto).toContain('a comparação é parcial');
    expect(texto).not.toContain('caíram');
  });

  it('sugere cortar em gasto flexível, nunca em moradia', () => {
    const resposta = responderSimulado(ctx, 'Onde dá pra cortar gastos?');
    expect(resposta).toContain('O mais fácil de ajustar é Lazer');
  });

  it('avisa quando não há despesas', () => {
    const vazio = analisarSimulado('despesas', { periodo: 'jan/27', despesas: resumirTransacoes([], null) }, hoje);
    expect(vazio.paragrafos[0]).toContain('Não há despesas em jan/27');
  });

  it('sugere reserva quando não existe e respeita metas já criadas', () => {
    const semReserva = sugerirMetas({ periodo: '', metas: [], despesaMediaMensal: 3000 }, hoje);
    expect(semReserva[0]).toMatchObject({ nome: 'Reserva de emergência', alvo: 18000 });

    const comReserva = sugerirMetas(
      { periodo: '', metas: [{ nome: 'Reserva de emergência', alvo: 1, guardado: 0, prazo: '2027-01', mesesRestantes: 1 }] },
      hoje,
    );
    expect(comReserva.some((s) => s.nome === 'Reserva de emergência')).toBe(false);
  });

  it('usa o "Sobre você" para sugerir metas', () => {
    const sugestoes = sugerirMetas({ periodo: '', metas: [], perfil: 'Quero viajar para o Japão' }, hoje);
    expect(sugestoes.map((s) => s.nome)).toContain('Próxima viagem');
  });

  it('não sugere imóvel se já existe meta de apartamento', () => {
    const sugestoes = sugerirMetas(
      {
        periodo: '',
        perfil: 'Quero comprar um apartamento',
        metas: [{ nome: 'Entrada do apartamento', alvo: 1, guardado: 0, prazo: '2030-01', mesesRestantes: 36 }],
      },
      hoje,
    );
    expect(sugestoes.map((s) => s.nome)).not.toContain('Entrada do imóvel');
  });
});

describe('segmentar', () => {
  it('separa os trechos em negrito', () => {
    expect(segmentar('Gastou **R$ 10** em lazer')).toEqual([
      { texto: 'Gastou ', forte: false },
      { texto: 'R$ 10', forte: true },
      { texto: ' em lazer', forte: false },
    ]);
  });
});
