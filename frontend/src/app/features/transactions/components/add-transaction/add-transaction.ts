// =====================================================================
// ADICIONAR TRANSAÇÃO (diálogo)
//
// Duas formas de adicionar:
//  - Manual: o usuário preenche descrição, valor, data e categoria.
//  - Extrato: envia OFX, CSV, Excel, PDF ou imagem; os lançamentos lidos
//    aparecem numa tabela de revisão antes de serem gravados.
//
// Uso:  <app-adicionar-transacao #dialogo tipo="despesa" [categorias]="..."
//                                (adicionada)="..." />
//       dialogo.abrir()
// =====================================================================

import { Component, ElementRef, inject, input, output, signal, viewChild } from '@angular/core';
import { RevisaoImportacao } from '../../../statement-import/components/import-review/import-review';
import { CODIGO_API, TipoTransacao, Transacao } from '../../models/transaction.model';
import { TransacoesService } from '../../data/transactions.service';

/** Valor especial do <select> que abre o campo de nova categoria. */
const NOVA_CATEGORIA = '__nova__';

@Component({
  selector: 'app-adicionar-transacao',
  templateUrl: './add-transaction.html',
  styleUrl: './add-transaction.css',
  imports: [RevisaoImportacao],
})
export class AdicionarTransacao {
  private readonly service = inject(TransacoesService);

  readonly tipo = input.required<TipoTransacao>();
  readonly categorias = input<string[]>([]);
  readonly adicionada = output<Transacao>();
  /** Quantos lançamentos vieram de um extrato importado. */
  readonly importadas = output<number>();

  protected readonly NOVA_CATEGORIA = NOVA_CATEGORIA;
  protected readonly modo = signal<'manual' | 'extrato'>('manual');
  protected readonly categoriaNova = signal(false);
  protected readonly erro = signal('');
  protected readonly salvando = signal(false);

  private readonly dialogo = viewChild.required<ElementRef<HTMLDialogElement>>('dialogo');
  private readonly formulario = viewChild<ElementRef<HTMLFormElement>>('formulario');
  /** Quem abriu o diálogo recebe o foco de volta ao fechar. */
  private origem: HTMLElement | null = null;

  /** Data de hoje no formato do <input type="date">. */
  protected hoje(): string {
    const d = new Date();
    return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
  }

  abrir(): void {
    this.origem = document.activeElement as HTMLElement | null;
    this.modo.set('manual');
    this.categoriaNova.set(false);
    this.erro.set('');
    this.salvando.set(false);
    this.formulario()?.nativeElement.reset();
    this.dialogo().nativeElement.showModal();
  }

  protected fechar(): void {
    this.dialogo().nativeElement.close();
  }

  /** Evento "close" do <dialog> (Esc, botão Cancelar ou depois de salvar). */
  protected aoFechar(): void {
    this.origem?.focus();
  }

  /** Clique no fundo escuro fecha o diálogo. */
  protected cliqueNoFundo(evento: MouseEvent): void {
    if (evento.target === this.dialogo().nativeElement) this.fechar();
  }

  protected aoImportar(quantidade: number): void {
    this.importadas.emit(quantidade);
    this.fechar();
  }

  protected aoEscolherCategoria(evento: Event): void {
    this.categoriaNova.set((evento.target as HTMLSelectElement).value === NOVA_CATEGORIA);
  }

  protected salvar(evento: SubmitEvent): void {
    evento.preventDefault();
    const dados = new FormData(evento.target as HTMLFormElement);
    const descricao = String(dados.get('descricao') ?? '').trim();
    const valor = Number(dados.get('valor'));
    const data = String(dados.get('data') ?? '') || this.hoje();
    const escolhida = String(dados.get('categoria') ?? '');
    const categoria = (escolhida === NOVA_CATEGORIA ? String(dados.get('novaCategoria') ?? '') : escolhida).trim();

    if (!descricao) return this.erro.set('Informe uma descrição.');
    if (!(valor > 0)) return this.erro.set('Informe um valor maior que zero.');
    if (!categoria) return this.erro.set('Escolha ou crie uma categoria.');
    if (this.salvando()) return;

    this.erro.set('');
    this.salvando.set(true);
    this.service
      .adicionar({
        description: descricao,
        amount: Math.round(valor * 100) / 100,
        date: `${data}T12:00:00`,
        type: CODIGO_API[this.tipo()],
        category: categoria,
      })
      .subscribe({
        next: (transacao) => {
          this.salvando.set(false);
          this.adicionada.emit(transacao);
          this.fechar();
        },
        error: () => {
          this.salvando.set(false);
          this.erro.set('Não foi possível salvar. Verifique se a API está rodando e tente de novo.');
        },
      });
  }
}
