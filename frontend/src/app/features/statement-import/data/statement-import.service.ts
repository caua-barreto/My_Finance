// =====================================================================
// STATEMENT IMPORT SERVICE (serviço de importação de extratos)
//
// O QUE FAZ: envia o extrato para a API e devolve os lançamentos lidos
//            como propostas para revisar. Nada é gravado aqui.
// USADO POR: import-review
// =====================================================================

import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, map, throwError } from 'rxjs';
import { API_URL } from '../../../core/api.config';
import { USE_SAMPLE_TRANSACTIONS } from '../../../core/sample-mode';
import { toProposal } from '../../proposals/data/proposal.mapper';
import type { TransactionKind } from '../../transactions/models/transaction.model';
import { StatementImportResult } from '../models/statement-import.model';
import { StatementImportResultDto } from './statement-import.dto';

@Injectable({ providedIn: 'root' })
export class StatementImportService {
  private readonly http = inject(HttpClient);

  /**
   * Lê um extrato e devolve propostas para revisar.
   * `kind`: aba de onde a importação foi aberta. Em Receitas, planilha só com
   * valores positivos continua receita.
   */
  read(file: File, kind?: TransactionKind): Observable<StatementImportResult> {
    if (USE_SAMPLE_TRANSACTIONS) {
      return throwError(() => ({ error: { mensagem: 'Importar precisa da API rodando (desligue USE_SAMPLE_TRANSACTIONS).' } }));
    }
    const form = new FormData();
    form.append('arquivo', file, file.name);
    const params = kind ? new HttpParams().set('aba', kind) : undefined;
    return this.http
      .post<StatementImportResultDto>(`${API_URL}/importacao`, form, { params })
      .pipe(map((dto) => ({ proposals: dto.propostas.map(toProposal), warnings: dto.avisos, source: dto.origem })));
  }
}
