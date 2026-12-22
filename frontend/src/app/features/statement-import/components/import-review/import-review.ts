// =====================================================================
// IMPORT REVIEW (revisão do extrato importado)
//
// O QUE FAZ: o modo "Extrato" do diálogo de adicionar.
// USADO POR: add-transaction
//
// FLUXO (signal "step"):
//   choose    ─► escolher o arquivo
//   reading   ─► a API lê (OFX/CSV/Excel no C#; PDF/imagem com IA)
//   reviewing ─► tabela de revisão (marcar, ajustar categoria/tipo)
//   saving    ─► "Adicionar N" grava tudo de uma vez
//
// Lançamentos que já existem no banco chegam desmarcados.
// =====================================================================

import { Component, computed, inject, input, output, signal } from '@angular/core';
import { batchErrorMessage } from '../../../../core/api-error';
import { formatCurrency } from '../../../../shared/currency.utils';
import { formatDate } from '../../../../shared/date.utils';
import { ProposalsService } from '../../../proposals/data/proposals.service';
import { Proposal } from '../../../proposals/models/proposal.model';
import { TransactionKind } from '../../../transactions/models/transaction.model';
import { StatementImportService } from '../../data/statement-import.service';
import { SOURCE_LABELS, StatementSource } from '../../models/statement-import.model';

interface ReviewRow {
  proposal: Proposal;
  selected: boolean;
  category: string;
  type: number; // 1 = receita, 2 = despesa
}

const ACCEPTED_FILES = '.ofx,.csv,.txt,.xlsx,.xlsm,.pdf,.png,.jpg,.jpeg,.webp';
const NEEDS_AI = /\.(pdf|png|jpe?g|webp)$/i;

@Component({
  selector: 'app-revisao-importacao',
  templateUrl: './import-review.html',
  styleUrl: './import-review.css',
})
export class ImportReview {
  private readonly statementImport = inject(StatementImportService);
  private readonly proposals = inject(ProposalsService);

  readonly categories = input<string[]>([]);
  /** Aba de onde a importação foi aberta (muda como valores sem sinal são lidos). */
  readonly kind = input<TransactionKind | undefined>(undefined);
  /** Quantos lançamentos foram gravados. */
  readonly completed = output<number>();
  readonly cancel = output<void>();

  protected readonly ACCEPTED_FILES = ACCEPTED_FILES;
  protected readonly step = signal<'choose' | 'reading' | 'reviewing' | 'saving'>('choose');
  protected readonly dragging = signal(false);
  protected readonly error = signal('');
  protected readonly fileName = signal('');
  protected readonly usesAi = signal(false);
  protected readonly source = signal<StatementSource | null>(null);
  protected readonly warnings = signal<string[]>([]);
  protected readonly rows = signal<ReviewRow[]>([]);

  protected readonly selectedCount = computed(() => this.rows().filter((row) => row.selected).length);
  protected readonly allSelected = computed(() => this.rows().length > 0 && this.selectedCount() === this.rows().length);
  protected readonly sourceLabel = computed(() => (this.source() ? SOURCE_LABELS[this.source()!] : ''));
  protected readonly allCategories = computed(() =>
    [...new Set([...this.categories(), ...this.rows().map((row) => row.category)].filter(Boolean))].sort((a, b) => a.localeCompare(b, 'pt-BR')),
  );

  protected readonly formatDate = formatDate;
  protected formatAmount(amount: number | null | undefined): string {
    return formatCurrency(amount ?? 0);
  }

  // ---------- escolher ----------

  protected onFileChosen(event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    input.value = '';
    if (file) this.readFile(file);
  }

  protected onDrop(event: DragEvent): void {
    event.preventDefault();
    this.dragging.set(false);
    const file = event.dataTransfer?.files?.[0];
    if (file) this.readFile(file);
  }

  protected onDrag(event: DragEvent, inside: boolean): void {
    event.preventDefault();
    this.dragging.set(inside);
  }

  readFile(file: File): void {
    if (file.size > 10 * 1024 * 1024) return this.error.set('O arquivo passa de 10 MB.');
    this.error.set('');
    this.fileName.set(file.name);
    this.usesAi.set(NEEDS_AI.test(file.name));
    this.step.set('reading');

    this.statementImport.read(file, this.kind()).subscribe({
      next: (r) => {
        this.source.set(r.source);
        this.warnings.set(r.warnings);
        this.rows.set(
          r.proposals.map((p) => ({
            proposal: p,
            selected: !p.isDuplicate,
            category: p.transaction?.category ?? '',
            type: p.transaction?.type ?? 2,
          })),
        );
        this.step.set(r.proposals.length ? 'reviewing' : 'choose');
        if (!r.proposals.length) this.error.set(r.warnings.at(-1) ?? 'Não encontrei lançamentos neste arquivo.');
      },
      error: (failure) => {
        this.step.set('choose');
        this.error.set(batchErrorMessage(failure, 'Não consegui ler este arquivo.'));
      },
    });
  }

  // ---------- revisar ----------

  protected toggle(index: number): void {
    this.rows.update((current) => current.map((row, i) => (i === index ? { ...row, selected: !row.selected } : row)));
  }

  protected toggleAll(): void {
    const select = !this.allSelected();
    this.rows.update((current) => current.map((row) => ({ ...row, selected: select })));
  }

  protected changeCategory(index: number, event: Event): void {
    const category = (event.target as HTMLInputElement).value.trim();
    this.rows.update((current) => current.map((row, i) => (i === index ? { ...row, category } : row)));
  }

  protected changeType(index: number, event: Event): void {
    const type = Number((event.target as HTMLSelectElement).value);
    this.rows.update((current) => current.map((row, i) => (i === index ? { ...row, type } : row)));
  }

  protected chooseAnotherFile(): void {
    this.step.set('choose');
    this.rows.set([]);
    this.warnings.set([]);
    this.error.set('');
  }

  protected add(): void {
    const chosen = this.rows().filter((row) => row.selected);
    if (!chosen.length || this.step() === 'saving') return;
    if (chosen.some((row) => !row.category)) return this.error.set('Preencha a categoria dos lançamentos marcados.');

    this.error.set('');
    this.step.set('saving');
    const batch: Proposal[] = chosen.map((row) => ({
      ...row.proposal,
      transaction: { ...row.proposal.transaction, category: row.category, type: row.type },
    }));
    this.proposals.apply(batch).subscribe({
      next: () => this.completed.emit(batch.length),
      error: (failure) => {
        this.step.set('reviewing');
        this.error.set(batchErrorMessage(failure, 'Não foi possível salvar. Nada foi gravado; tente de novo.'));
      },
    });
  }
}
