// =====================================================================
// SERVIÇO DE TRANSAÇÕES
//
// Único lugar que conversa com a API sobre transações.
// Se a rota mudar, só este arquivo precisa ser alterado.
// =====================================================================

import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { Transacao } from './transacao.model';

const ROTA_TRANSACOES = 'http://localhost:5036/api/transactions';

@Injectable({ providedIn: 'root' }) // uma instância só, compartilhada pelo app todo
export class TransacoesService {
  private readonly http = inject(HttpClient);

  /** GET /api/transactions → todas as transações (receitas e despesas). */
  listar(): Observable<Transacao[]> {
    return this.http.get<Transacao[]>(ROTA_TRANSACOES);
  }
}
