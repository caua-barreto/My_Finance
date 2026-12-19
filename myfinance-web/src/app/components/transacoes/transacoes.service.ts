// =====================================================================
// SERVIÇO DE TRANSAÇÕES
//
// Único lugar que conversa com a API sobre transações.
// Se a rota mudar, só este arquivo precisa ser alterado.
// Com USAR_DADOS_DE_EXEMPLO ligado, devolve dados locais (sem API).
//
// Lançamentos adicionados à mão ficam em "locais", salvos no navegador,
// até existir a rota de criação ligada ao frontend.
// =====================================================================

import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, delay, of } from 'rxjs';
import { signalPersistido } from '../../dados/armazenamento';
import { USAR_DADOS_DE_EXEMPLO, transacoesDeExemplo } from '../../dados/exemplo';
import { Transacao } from './transacao.model';

const ROTA_TRANSACOES = 'http://localhost:5036/api/transactions';

/** O que o formulário manual informa; o id é criado aqui. */
export type NovaTransacao = Omit<Transacao, 'id'>;

@Injectable({ providedIn: 'root' }) // uma instância só, compartilhada pelo app todo
export class TransacoesService {
  private readonly http = inject(HttpClient);

  /** Lançamentos criados no app, salvos no navegador. */
  readonly locais = signalPersistido<Transacao[]>('transacoes-locais', []);

  /** GET /api/transactions → todas as transações (receitas e despesas). */
  listar(): Observable<Transacao[]> {
    if (USAR_DADOS_DE_EXEMPLO) return of(transacoesDeExemplo()).pipe(delay(250));
    return this.http.get<Transacao[]>(ROTA_TRANSACOES);
  }

  /** Adiciona um lançamento manual. Ids negativos não colidem com os da API. */
  adicionar(nova: NovaTransacao): Transacao {
    const transacao: Transacao = { ...nova, id: -Date.now() };
    this.locais.update((lista) => [...lista, transacao]);
    return transacao;
  }
}
