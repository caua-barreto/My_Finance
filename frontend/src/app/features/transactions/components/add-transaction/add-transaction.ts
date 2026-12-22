// =====================================================================
// ADD TRANSACTION (diálogo de adicionar transação)
//
// O QUE FAZ: duas formas de adicionar.
//   - manual:    o usuário preenche descrição, valor, data e categoria.
//   - statement: envia OFX, CSV, Excel, PDF ou imagem; os lançamentos lidos
//                aparecem numa tabela de revisão antes de serem gravados.
// USADO POR: transactions-panel
//
// Uso:  <app-adicionar-transacao #dialog kind="despesa" [categories]="..."
//                                (added)="..." />
//       dialog.open()
// =====================================================================

import { Component, ElementRef, inject, input, output, signal, viewChild } from '@angular/core';
import { ImportReview } from '../../../statement-import/components/import-review/import-review';
import { TransactionsService } from '../../data/transactions.service';
import { Transaction, TRANSACTION_TYPE_CODE, TransactionKind } from '../../models/transaction.model';

/** Valor especial do <select> que abre o campo de nova categoria. */
const NEW_CATEGORY = '__new__';

@Component({
  selector: 'app-adicionar-transacao',
  templateUrl: './add-transaction.html',
  styleUrl: './add-transaction.css',
  imports: [ImportReview],
})
export class AddTransaction {
  private readonly service = inject(TransactionsService);

  readonly kind = input.required<TransactionKind>();
  readonly categories = input<string[]>([]);
  readonly added = output<Transaction>();
  /** Quantos lançamentos vieram de um extrato importado. */
  readonly imported = output<number>();

  protected readonly NEW_CATEGORY = NEW_CATEGORY;
  protected readonly mode = signal<'manual' | 'statement'>('manual');
  protected readonly creatingCategory = signal(false);
  protected readonly error = signal('');
  protected readonly saving = signal(false);

  private readonly dialog = viewChild.required<ElementRef<HTMLDialogElement>>('dialog');
  private readonly form = viewChild<ElementRef<HTMLFormElement>>('form');
  /** Quem abriu o diálogo recebe o foco de volta ao fechar. */
  private opener: HTMLElement | null = null;

  /** Data de hoje no formato do <input type="date">. */
  protected today(): string {
    const d = new Date();
    return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
  }

  open(): void {
    this.opener = document.activeElement as HTMLElement | null;
    this.mode.set('manual');
    this.creatingCategory.set(false);
    this.error.set('');
    this.saving.set(false);
    this.form()?.nativeElement.reset();
    this.dialog().nativeElement.showModal();
  }

  protected close(): void {
    this.dialog().nativeElement.close();
  }

  /** Evento "close" do <dialog> (Esc, botão Cancelar ou depois de salvar). */
  protected onClosed(): void {
    this.opener?.focus();
  }

  /** Clique no fundo escuro fecha o diálogo. */
  protected onBackdropClick(event: MouseEvent): void {
    if (event.target === this.dialog().nativeElement) this.close();
  }

  protected onImported(count: number): void {
    this.imported.emit(count);
    this.close();
  }

  protected onCategoryChosen(event: Event): void {
    this.creatingCategory.set((event.target as HTMLSelectElement).value === NEW_CATEGORY);
  }

  protected save(event: SubmitEvent): void {
    event.preventDefault();
    const formData = new FormData(event.target as HTMLFormElement);
    const description = String(formData.get('description') ?? '').trim();
    const amount = Number(formData.get('amount'));
    const date = String(formData.get('date') ?? '') || this.today();
    const chosen = String(formData.get('category') ?? '');
    const category = (chosen === NEW_CATEGORY ? String(formData.get('newCategory') ?? '') : chosen).trim();

    if (!description) return this.error.set('Informe uma descrição.');
    if (!(amount > 0)) return this.error.set('Informe um valor maior que zero.');
    if (!category) return this.error.set('Escolha ou crie uma categoria.');
    if (this.saving()) return;

    this.error.set('');
    this.saving.set(true);
    this.service
      .add({
        description: description,
        amount: Math.round(amount * 100) / 100,
        date: `${date}T12:00:00`,
        type: TRANSACTION_TYPE_CODE[this.kind()],
        category: category,
      })
      .subscribe({
        next: (transaction) => {
          this.saving.set(false);
          this.added.emit(transaction);
          this.close();
        },
        error: () => {
          this.saving.set(false);
          this.error.set('Não foi possível salvar. Verifique se a API está rodando e tente de novo.');
        },
      });
  }
}
