// =====================================================================
// SERVIÇO DE TRANSAÇÕES
//
// Único lugar que conversa com a API sobre transações.
// Se a rota mudar, só este arquivo precisa ser alterado.
// Com TRANSACOES_DE_EXEMPLO ligado, devolve dados locais (sem API).
//
// Lançamentos adicionados à mão vão para o banco (POST) e ficam também
// em "novas", para aparecerem na hora em todas as telas abertas.
// =====================================================================

import { HttpClient } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { Observable, delay, of, tap } from 'rxjs';
import { TRANSACOES_DE_EXEMPLO, transacoesDeExemplo } from '../../../core/sample-mode';
import { Transacao } from '../models/transaction.model';
import { API } from '../../../core/api.config';

const ROTA_TRANSACOES = `${API}/transactions`;

/** O que o formulário manual informa; o id é o banco que cria. */
export type NovaTransacao = Omit<Transacao, 'id'>;

@Injectable({ providedIn: 'root' }) // uma instância só, compartilhada pelo app todo
export class TransacoesService {
  private readonly http = inject(HttpClient);

  /** Lançamentos criados nesta sessão, para as telas não precisarem buscar tudo de novo. */
  readonly novas = signal<Transacao[]>([]);
  /** Lançamentos excluídos nesta sessão (pelo chat ou pela importação). */
  readonly excluidas = signal<ReadonlySet<number>>(new Set());

  constructor() {
    // Antes os lançamentos manuais ficavam só no navegador; agora vão para o banco.
    globalThis.localStorage?.removeItem('myfinance:transacoes-locais');
  }

  /** GET /api/transactions → todas as transações (receitas e despesas). */
  listar(): Observable<Transacao[]> {
    if (TRANSACOES_DE_EXEMPLO) return of(transacoesDeExemplo()).pipe(delay(250));
    return this.http.get<Transacao[]>(ROTA_TRANSACOES);
  }

  /** POST /api/transactions → grava no banco e devolve a transação com o id criado. */
  adicionar(nova: NovaTransacao): Observable<Transacao> {
    const pedido = TRANSACOES_DE_EXEMPLO
      ? of<Transacao>({ ...nova, id: -Date.now() }).pipe(delay(300))
      : this.http.post<Transacao>(ROTA_TRANSACOES, nova);
    return pedido.pipe(tap((criada) => this.novas.update((lista) => [...lista, criada])));
  }

  /**
   * Resultado de /api/propostas/aplicar: criadas e alteradas entram em "novas"
   * (a versão nova substitui a antiga), excluídas somem de todas as telas.
   */
  registrar(gravadas: Transacao[], excluidas: number[] = []): void {
    if (gravadas.length) {
      const porId = new Map(gravadas.map((t) => [t.id, t]));
      this.novas.update((lista) => [...lista.filter((t) => !porId.has(t.id)), ...gravadas]);
    }
    if (excluidas.length) this.excluidas.update((ids) => new Set([...ids, ...excluidas]));
  }

  /** Lista buscada + criadas/alteradas nesta sessão − excluídas. */
  juntar(base: Transacao[]): Transacao[] {
    const novas = new Map(this.novas().map((t) => [t.id, t]));
    const excluidas = this.excluidas();
    const ids = new Set(base.map((t) => t.id));
    return [...base.map((t) => novas.get(t.id) ?? t), ...this.novas().filter((t) => !ids.has(t.id))].filter(
      (t) => !excluidas.has(t.id),
    );
  }
}
