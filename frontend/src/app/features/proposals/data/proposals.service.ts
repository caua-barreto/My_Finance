// =====================================================================
// PROPOSTAS: mudanças sugeridas pela IA (chat) ou pela importação.
//
// Nada é gravado até a pessoa confirmar. Confirmar manda as propostas
// para POST /api/propostas/aplicar, que valida e grava tudo de uma vez
// (ou nada, se alguma for inválida). Depois disso as telas se atualizam
// sozinhas: transações pelo TransacoesService, carteira pelo CarteiraService.
// =====================================================================

import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, delay, of, tap, throwError } from 'rxjs';
import type { TipoTransacao, Transacao } from '../../transactions/models/transaction.model';
import { TransacoesService } from '../../transactions/data/transactions.service';
import { CarteiraService } from '../../investments/data/portfolio.service';
import { TRANSACOES_DE_EXEMPLO } from '../../../core/sample-mode';
import { API } from '../../../core/api.config';


export type AcaoDaProposta = 'criar' | 'alterar' | 'excluir';
export type EntidadeDaProposta = 'transacao' | 'investimento';

export interface DadosDaTransacao {
  descricao?: string | null;
  valor?: number | null;
  data?: string | null; // ISO
  tipo?: number | null; // 1 = receita, 2 = despesa
  categoria?: string | null;
}

export interface DadosDoInvestimento {
  ticker?: string | null;
  quantidade?: number | null;
  precoMedio?: number | null;
  data?: string | null;
}

/** Exatamente como a API devolve e recebe. */
export interface Proposta {
  acao: AcaoDaProposta;
  entidade: EntidadeDaProposta;
  id?: number | null;
  transacao?: DadosDaTransacao | null;
  investimento?: DadosDoInvestimento | null;
  motivo?: string | null;
  duplicada?: boolean;
  origem?: string | null;
}

export interface ResultadoAplicar {
  transacoes: Transacao[];
  transacoesExcluidas: number[];
  investimentos: unknown[];
  investimentosExcluidos: number[];
}

export type OrigemDaImportacao = 'ofx' | 'csv' | 'excel' | 'pdf-texto' | 'ocr';

export interface ResultadoDaImportacao {
  propostas: Proposta[];
  avisos: string[];
  origem: OrigemDaImportacao;
}

export const ROTULO_DA_ORIGEM: Record<OrigemDaImportacao, string> = {
  ofx: 'Lido do OFX',
  csv: 'Lido do CSV',
  excel: 'Lido da planilha',
  'pdf-texto': 'Lido do PDF pela IA',
  ocr: 'Lido por OCR e IA',
};

const reais = new Intl.NumberFormat('pt-BR', { style: 'currency', currency: 'BRL' });

export function formatarData(iso: string | null | undefined): string {
  if (!iso) return '';
  const [ano, mes, dia] = iso.slice(0, 10).split('-');
  return `${dia}/${mes}/${ano}`;
}

/** Título e linha de detalhe para mostrar uma proposta num cartão. */
export function descreverProposta(p: Proposta): { titulo: string; detalhe: string } {
  if (p.entidade === 'investimento') {
    const i = p.investimento ?? {};
    const titulo = { criar: 'Adicionar investimento', alterar: 'Corrigir investimento', excluir: 'Excluir investimento' }[p.acao];
    const partes = [
      i.ticker,
      i.quantidade != null ? `${i.quantidade} ${i.quantidade === 1 ? 'cota' : 'cotas'}` : null,
      i.precoMedio != null ? `preço médio ${reais.format(i.precoMedio)}` : null,
      i.data && p.acao !== 'excluir' ? formatarData(i.data) : null,
    ];
    return { titulo, detalhe: partes.filter(Boolean).join(' · ') };
  }

  const t = p.transacao ?? {};
  const tipo = t.tipo === 1 ? 'receita' : 'despesa';
  const titulo = { criar: `Adicionar ${tipo}`, alterar: 'Corrigir lançamento', excluir: 'Excluir lançamento' }[p.acao];
  const novo = p.acao === 'alterar';
  const partes = [
    t.descricao ? (novo ? `descrição: ${t.descricao}` : t.descricao) : null,
    t.valor != null ? (novo ? `valor: ${reais.format(t.valor)}` : reais.format(t.valor)) : null,
    t.data ? (novo ? `data: ${formatarData(t.data)}` : formatarData(t.data)) : null,
    t.categoria ? (novo ? `categoria: ${t.categoria}` : t.categoria) : null,
    novo && t.tipo ? `tipo: ${tipo}` : null,
  ];
  return { titulo, detalhe: partes.filter(Boolean).join(' · ') };
}

/** Mensagem de erro de /aplicar ou /importacao, pronta para a tela. */
export function mensagemDaFalha(falha: unknown, padrao: string): string {
  const r = falha as { status?: number; error?: { mensagem?: unknown; erros?: { mensagem?: unknown }[] } } | null;
  if (r?.status === 0) return 'Não foi possível falar com a API. Verifique se ela está rodando.';
  const primeiro = r?.error?.erros?.[0]?.mensagem;
  if (typeof primeiro === 'string' && primeiro) return primeiro;
  const mensagem = r?.error?.mensagem;
  return typeof mensagem === 'string' && mensagem ? mensagem : padrao;
}

@Injectable({ providedIn: 'root' })
export class PropostasService {
  private readonly http = inject(HttpClient);
  private readonly transacoes = inject(TransacoesService);
  private readonly carteira = inject(CarteiraService);

  /** Grava as propostas aceitas e atualiza as telas abertas. */
  aplicar(propostas: Proposta[]): Observable<ResultadoAplicar> {
    const pedido = TRANSACOES_DE_EXEMPLO
      ? of(simular(propostas)).pipe(delay(300))
      : this.http.post<ResultadoAplicar>(`${API}/propostas/aplicar`, { propostas });
    return pedido.pipe(
      tap((r) => {
        this.transacoes.registrar(r.transacoes, r.transacoesExcluidas);
        if (r.investimentos.length || r.investimentosExcluidos.length) this.carteira.carregar();
      }),
    );
  }

  /** Lê um extrato e devolve propostas para revisar. Nada é gravado. */
  /** `aba`: de onde a importação foi aberta. Em Receitas, planilha só com valores positivos continua receita. */
  importar(arquivo: File, aba?: TipoTransacao): Observable<ResultadoDaImportacao> {
    if (TRANSACOES_DE_EXEMPLO) {
      return throwError(() => ({ error: { mensagem: 'Importar precisa da API rodando (desligue TRANSACOES_DE_EXEMPLO).' } }));
    }
    const formulario = new FormData();
    formulario.append('arquivo', arquivo, arquivo.name);
    const params = aba ? new HttpParams().set('aba', aba) : undefined;
    return this.http.post<ResultadoDaImportacao>(`${API}/importacao`, formulario, { params });
  }
}

/** Modo de exemplo (sem API): cria e exclui localmente. */
function simular(propostas: Proposta[]): ResultadoAplicar {
  const agora = Date.now();
  return {
    transacoes: propostas
      .filter((p) => p.entidade === 'transacao' && p.acao === 'criar' && p.transacao)
      .map((p, i) => ({
        id: -(agora + i),
        description: p.transacao!.descricao ?? null,
        amount: p.transacao!.valor ?? 0,
        date: p.transacao!.data ?? new Date().toISOString(),
        type: p.transacao!.tipo ?? 2,
        category: p.transacao!.categoria ?? null,
      })),
    transacoesExcluidas: propostas.filter((p) => p.entidade === 'transacao' && p.acao === 'excluir' && p.id).map((p) => p.id!),
    investimentos: [],
    investimentosExcluidos: [],
  };
}
