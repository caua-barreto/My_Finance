// =====================================================================
// IMPORTAR EXTRATO (modo "Extrato" do diálogo de adicionar)
//
//   escolher arquivo ─► API lê (OFX/CSV/Excel no C#; PDF/imagem com IA)
//                    ─► tabela de revisão (marcar, ajustar categoria/tipo)
//                    ─► "Adicionar N" grava tudo de uma vez
//
// Lançamentos que já existem no banco chegam desmarcados.
// =====================================================================

import { Component, computed, inject, input, output, signal } from '@angular/core';
import {
  OrigemDaImportacao,
  PropostasService,
  Proposta,
  ROTULO_DA_ORIGEM,
  formatarData,
  mensagemDaFalha,
} from '../../../proposals/data/proposals.service';
import type { TipoTransacao } from '../../../transactions/models/transaction.model';

interface Linha {
  proposta: Proposta;
  marcada: boolean;
  categoria: string;
  tipo: number; // 1 = receita, 2 = despesa
}

const ACEITOS = '.ofx,.csv,.txt,.xlsx,.xlsm,.pdf,.png,.jpg,.jpeg,.webp';
const PRECISAM_DE_IA = /\.(pdf|png|jpe?g|webp)$/i;
const reais = new Intl.NumberFormat('pt-BR', { style: 'currency', currency: 'BRL' });

@Component({
  selector: 'app-revisao-importacao',
  templateUrl: './import-review.html',
  styleUrl: './import-review.css',
})
export class RevisaoImportacao {
  private readonly propostas = inject(PropostasService);

  readonly categorias = input<string[]>([]);
  /** Aba de onde a importação foi aberta (muda como valores sem sinal são lidos). */
  readonly tipo = input<TipoTransacao | undefined>(undefined);
  /** Quantos lançamentos foram gravados. */
  readonly concluida = output<number>();
  readonly cancelar = output<void>();

  protected readonly ACEITOS = ACEITOS;
  protected readonly etapa = signal<'escolher' | 'lendo' | 'revisando' | 'gravando'>('escolher');
  protected readonly arrastando = signal(false);
  protected readonly erro = signal('');
  protected readonly nomeDoArquivo = signal('');
  protected readonly vaiParaIa = signal(false);
  protected readonly origem = signal<OrigemDaImportacao | null>(null);
  protected readonly avisos = signal<string[]>([]);
  protected readonly linhas = signal<Linha[]>([]);

  protected readonly marcadas = computed(() => this.linhas().filter((l) => l.marcada).length);
  protected readonly todasMarcadas = computed(() => this.linhas().length > 0 && this.marcadas() === this.linhas().length);
  protected readonly rotuloDaOrigem = computed(() => (this.origem() ? ROTULO_DA_ORIGEM[this.origem()!] : ''));
  protected readonly todasAsCategorias = computed(() =>
    [...new Set([...this.categorias(), ...this.linhas().map((l) => l.categoria)].filter(Boolean))].sort((a, b) => a.localeCompare(b, 'pt-BR')),
  );

  protected readonly formatarData = formatarData;
  protected reais(valor: number | null | undefined): string {
    return reais.format(valor ?? 0);
  }

  // ---------- escolher ----------

  protected aoEscolher(evento: Event): void {
    const campo = evento.target as HTMLInputElement;
    const arquivo = campo.files?.[0];
    campo.value = '';
    if (arquivo) this.ler(arquivo);
  }

  protected aoSoltar(evento: DragEvent): void {
    evento.preventDefault();
    this.arrastando.set(false);
    const arquivo = evento.dataTransfer?.files?.[0];
    if (arquivo) this.ler(arquivo);
  }

  protected aoArrastar(evento: DragEvent, dentro: boolean): void {
    evento.preventDefault();
    this.arrastando.set(dentro);
  }

  ler(arquivo: File): void {
    if (arquivo.size > 10 * 1024 * 1024) return this.erro.set('O arquivo passa de 10 MB.');
    this.erro.set('');
    this.nomeDoArquivo.set(arquivo.name);
    this.vaiParaIa.set(PRECISAM_DE_IA.test(arquivo.name));
    this.etapa.set('lendo');

    this.propostas.importar(arquivo, this.tipo()).subscribe({
      next: (r) => {
        this.origem.set(r.origem);
        this.avisos.set(r.avisos);
        this.linhas.set(
          r.propostas.map((p) => ({
            proposta: p,
            marcada: !p.duplicada,
            categoria: p.transacao?.categoria ?? '',
            tipo: p.transacao?.tipo ?? 2,
          })),
        );
        this.etapa.set(r.propostas.length ? 'revisando' : 'escolher');
        if (!r.propostas.length) this.erro.set(r.avisos.at(-1) ?? 'Não encontrei lançamentos neste arquivo.');
      },
      error: (falha) => {
        this.etapa.set('escolher');
        this.erro.set(mensagemDaFalha(falha, 'Não consegui ler este arquivo.'));
      },
    });
  }

  // ---------- revisar ----------

  protected alternar(indice: number): void {
    this.linhas.update((ls) => ls.map((l, i) => (i === indice ? { ...l, marcada: !l.marcada } : l)));
  }

  protected alternarTodas(): void {
    const marcar = !this.todasMarcadas();
    this.linhas.update((ls) => ls.map((l) => ({ ...l, marcada: marcar })));
  }

  protected mudarCategoria(indice: number, evento: Event): void {
    const categoria = (evento.target as HTMLInputElement).value.trim();
    this.linhas.update((ls) => ls.map((l, i) => (i === indice ? { ...l, categoria } : l)));
  }

  protected mudarTipo(indice: number, evento: Event): void {
    const tipo = Number((evento.target as HTMLSelectElement).value);
    this.linhas.update((ls) => ls.map((l, i) => (i === indice ? { ...l, tipo } : l)));
  }

  protected outroArquivo(): void {
    this.etapa.set('escolher');
    this.linhas.set([]);
    this.avisos.set([]);
    this.erro.set('');
  }

  protected adicionar(): void {
    const escolhidas = this.linhas().filter((l) => l.marcada);
    if (!escolhidas.length || this.etapa() === 'gravando') return;
    if (escolhidas.some((l) => !l.categoria)) return this.erro.set('Preencha a categoria dos lançamentos marcados.');

    this.erro.set('');
    this.etapa.set('gravando');
    const lote: Proposta[] = escolhidas.map((l) => ({
      ...l.proposta,
      transacao: { ...l.proposta.transacao, categoria: l.categoria, tipo: l.tipo },
    }));
    this.propostas.aplicar(lote).subscribe({
      next: () => this.concluida.emit(lote.length),
      error: (falha) => {
        this.etapa.set('revisando');
        this.erro.set(mensagemDaFalha(falha, 'Não foi possível salvar. Nada foi gravado; tente de novo.'));
      },
    });
  }
}
