// =====================================================================
// TRANSACTIONS SERVICE (serviço de transações)
//
// O QUE FAZ: único lugar que conversa com a API sobre transações.
//            Se a rota mudar, só este arquivo precisa ser alterado.
// USADO POR: transactions-panel, add-transaction, overview, goals, proposals
//
// COMO AS TELAS SE ATUALIZAM SEM BUSCAR TUDO DE NOVO:
//   lista da API + added (criadas/alteradas agora) − deleted ─► merge()
//
// Com USE_SAMPLE_TRANSACTIONS ligado, devolve dados locais (sem API).
// =====================================================================

import { HttpClient } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { Observable, delay, of, tap } from 'rxjs';
import { API_URL } from '../../../core/api.config';
import { USE_SAMPLE_TRANSACTIONS } from '../../../core/sample-mode';
import { Transaction } from '../models/transaction.model';
import { sampleTransactions } from './transactions.sample';

const TRANSACTIONS_URL = `${API_URL}/transactions`;

/** O que o formulário manual informa; o id é o banco que cria. */
export type NewTransaction = Omit<Transaction, 'id'>;

@Injectable({ providedIn: 'root' }) // uma instância só, compartilhada pelo app todo
export class TransactionsService {
  private readonly http = inject(HttpClient);

  /** Lançamentos criados ou alterados nesta sessão. */
  readonly added = signal<Transaction[]>([]);
  /** Lançamentos excluídos nesta sessão (pelo chat ou pela importação). */
  readonly deleted = signal<ReadonlySet<number>>(new Set());

  constructor() {
    // Antes os lançamentos manuais ficavam só no navegador; agora vão para o banco.
    globalThis.localStorage?.removeItem('myfinance:transacoes-locais');
  }

  /** GET /api/transactions → todas as transações (receitas e despesas). */
  list(): Observable<Transaction[]> {
    if (USE_SAMPLE_TRANSACTIONS) return of(sampleTransactions()).pipe(delay(250));
    return this.http.get<Transaction[]>(TRANSACTIONS_URL);
  }

  /** POST /api/transactions → grava no banco e devolve a transação com o id criado. */
  add(newTransaction: NewTransaction): Observable<Transaction> {
    const request = USE_SAMPLE_TRANSACTIONS
      ? of<Transaction>({ ...newTransaction, id: -Date.now() }).pipe(delay(300))
      : this.http.post<Transaction>(TRANSACTIONS_URL, newTransaction);
    return request.pipe(tap((created) => this.added.update((list) => [...list, created])));
  }

  /**
   * Resultado de /api/propostas/aplicar: criadas e alteradas entram em "added"
   * (a versão nova substitui a antiga), excluídas somem de todas as telas.
   */
  register(saved: Transaction[], deletedIds: number[] = []): void {
    if (saved.length) {
      const byId = new Map(saved.map((t) => [t.id, t]));
      this.added.update((list) => [...list.filter((t) => !byId.has(t.id)), ...saved]);
    }
    if (deletedIds.length) this.deleted.update((ids) => new Set([...ids, ...deletedIds]));
  }

  /** Lista buscada + criadas/alteradas nesta sessão − excluídas. */
  merge(base: Transaction[]): Transaction[] {
    const added = new Map(this.added().map((t) => [t.id, t]));
    const deleted = this.deleted();
    const ids = new Set(base.map((t) => t.id));
    return [...base.map((t) => added.get(t.id) ?? t), ...this.added().filter((t) => !ids.has(t.id))].filter(
      (t) => !deleted.has(t.id),
    );
  }
}
