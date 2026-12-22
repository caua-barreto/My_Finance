// =====================================================================
// METAS
//
// 1. "Sobre você": texto livre que a IA usa como contexto.
// 2. Análise da IA, com metas sugeridas (o usuário aceita ou descarta).
// 3. Metas atuais: guardar valor, criar e remover.
// Tudo fica salvo no navegador (MetasService).
// =====================================================================

import { Component, computed, inject, signal } from '@angular/core';
import { signalPersistido } from '../../core/persisted-signal';
import { MetasService } from './data/goals.service';
import { Meta } from '../../core/models';
import { daquiAMeses } from '../../core/sample-mode';
import { AnalistaService } from '../ai/data/analyst.service';
import { BlocoAnalise } from '../ai/components/analysis-block/analysis-block';
import { TextoIa } from '../ai/components/ai-text/ai-text';
import { ContextoFinanceiro, mediasMensais, mesesAte, metasNoContexto } from '../ai/data/financial-context';
import { MetaSugerida } from '../ai/models/ai.model';
import { Transacao } from '../transactions/models/transaction.model';
import { chaveMes, formatarReais, normalizar } from '../transactions/data/transaction-calculations';
import { TransacoesService } from '../transactions/data/transactions.service';

const NOMES_MESES = ['jan', 'fev', 'mar', 'abr', 'mai', 'jun', 'jul', 'ago', 'set', 'out', 'nov', 'dez'];

@Component({
  selector: 'app-metas',
  imports: [BlocoAnalise, TextoIa],
  styleUrl: './goals.css',
  templateUrl: './goals.html',
})
export class Metas {
  private readonly service = inject(MetasService);
  private readonly transacoes = inject(TransacoesService);
  private readonly analista = inject(AnalistaService);

  protected readonly formatarReais = formatarReais;
  protected readonly arredondar = Math.round;

  protected readonly metas = this.service.metas;
  protected readonly perfil = this.service.perfil;
  protected readonly totalGuardado = this.service.totalGuardado;
  protected readonly totalAlvo = this.service.totalAlvo;

  /** Meta com o campo "guardar valor" aberto (só uma por vez). */
  protected readonly aberta = signal<number | null>(null);
  /** Meta esperando a confirmação de remoção. */
  protected readonly removendo = signal<number | null>(null);
  protected readonly criando = signal(false);

  /** Nomes das sugestões que o usuário descartou. */
  private readonly descartadas = signalPersistido<string[]>('sugestoes-descartadas', []);

  // ---------- Totais ----------
  protected readonly concluidas = computed(() => this.metas().filter((m) => m.guardado >= m.alvo).length);
  protected readonly progressoGeral = computed(() =>
    this.totalAlvo() ? (this.totalGuardado() / this.totalAlvo()) * 100 : 0,
  );

  // ---------- Contexto para a IA ----------
  private readonly lancamentos = signal<Transacao[] | null>(null);
  protected readonly falhouAoCarregar = signal(false);

  protected readonly contexto = computed<ContextoFinanceiro | null>(() => {
    const base = this.lancamentos();
    if (!base) return null;
    const medias = mediasMensais(this.transacoes.juntar(base), chaveMes(new Date()));
    return {
      periodo: 'os últimos 3 meses',
      metas: metasNoContexto(this.metas()),
      perfil: this.perfil(),
      sobraMediaMensal: medias.sobra,
      despesaMediaMensal: medias.despesa,
    };
  });

  /** Sugestões da última análise, sem as já criadas ou descartadas. */
  protected readonly sugestoes = computed<MetaSugerida[]>(() => {
    const todas = this.analista.analises().metas?.analise.sugestoesDeMetas ?? [];
    const existentes = new Set(this.metas().map((m) => normalizar(m.nome)));
    const descartadas = new Set(this.descartadas());
    return todas.filter((s) => !existentes.has(normalizar(s.nome)) && !descartadas.has(s.nome));
  });

  constructor() {
    this.carregar();
  }

  /** Uma falha vira aviso com "Tentar de novo" (antes virava lista vazia e a IA via sobra de R$ 0,00). */
  protected carregar(): void {
    this.falhouAoCarregar.set(false);
    this.transacoes.listar().subscribe({
      next: (lista) => this.lancamentos.set(lista),
      error: (erro) => {
        console.error('Falha ao buscar transações', erro);
        this.falhouAoCarregar.set(true);
      },
    });
  }

  // ---------- Por meta ----------
  protected percentual(m: Meta): number {
    return Math.min(100, (m.guardado / m.alvo) * 100);
  }

  protected falta(m: Meta): number {
    return Math.max(0, m.alvo - m.guardado);
  }

  protected porMes(m: { alvo: number; guardado: number; prazo: string }): number {
    return Math.max(0, m.alvo - m.guardado) / mesesAte(m.prazo);
  }

  protected nomePrazo(prazo: string): string {
    const [ano, mes] = prazo.split('-');
    return `${NOMES_MESES[Number(mes) - 1]}/${ano}`;
  }

  // ---------- Ações ----------
  protected aoEscreverPerfil(evento: Event): void {
    this.perfil.set((evento.target as HTMLTextAreaElement).value);
  }

  protected alternarCampo(id: number): void {
    this.aberta.update((atual) => (atual === id ? null : id));
  }

  protected guardar(id: number, campo: HTMLInputElement): void {
    this.service.guardar(id, Number(campo.value));
    this.aberta.set(null);
  }

  protected remover(id: number): void {
    this.service.remover(id);
    this.removendo.set(null);
  }

  protected aceitar(sugestao: MetaSugerida): void {
    this.service.criar({ nome: sugestao.nome, alvo: sugestao.alvo, prazo: sugestao.prazo, origem: 'ia' });
  }

  protected descartar(sugestao: MetaSugerida): void {
    this.descartadas.update((lista) => [...lista, sugestao.nome]);
  }

  protected criar(evento: SubmitEvent): void {
    evento.preventDefault();
    const form = evento.target as HTMLFormElement;
    const dados = new FormData(form);
    const nome = String(dados.get('nome') ?? '').trim();
    const alvo = Number(dados.get('alvo'));
    const prazo = String(dados.get('prazo') ?? '') || daquiAMeses(12);
    if (!nome || !(alvo > 0)) return;

    this.service.criar({ nome, alvo, prazo, origem: 'manual' });
    form.reset();
    this.criando.set(false);
  }
}
