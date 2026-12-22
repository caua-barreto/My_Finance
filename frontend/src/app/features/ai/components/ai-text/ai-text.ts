// =====================================================================
// TEXTO DA IA
//
// Mostra um texto escrito pela IA com a formatação que ela usa:
//  - **negrito**  → <strong>
//  - linhas "- item" → lista
// Sem innerHTML: o texto vira elementos do Angular, então nada que a IA
// escreva é interpretado como HTML.
//
// Uso:  <app-texto-ia [texto]="mensagem.texto" />
//       <app-texto-ia [texto]="insight.texto" [emLinha]="true" />  (só negrito, sem parágrafos)
// =====================================================================

import { Component, computed, input } from '@angular/core';
import { blocosDeTexto, segmentar } from '../../models/ai.model';

@Component({
  selector: 'app-texto-ia',
  template: `
    @if (emLinha()) {
      @for (s of trechos(); track $index) {@if (s.forte) {<strong>{{ s.texto }}</strong>} @else {{{ s.texto }}}}
    } @else {
      @for (b of blocos(); track $index) {
        @if (b.tipo === 'lista') {
          <ul>
            @for (item of b.itens; track $index) {
              <li>@for (s of item; track $index) {@if (s.forte) {<strong>{{ s.texto }}</strong>} @else {{{ s.texto }}}}</li>
            }
          </ul>
        } @else {
          <p>@for (s of b.trechos; track $index) {@if (s.forte) {<strong>{{ s.texto }}</strong>} @else {{{ s.texto }}}}</p>
        }
      }
    }
  `,
  styles: `
    :host { display: contents; }
    p, ul { margin: 0; }
    p + p, p + ul, ul + p, ul + ul { margin-top: 0.5rem; }
    ul { padding-left: 1.125rem; }
    li + li { margin-top: 0.25rem; }
    li::marker { color: var(--cor-verde); }
    strong { font-weight: 650; color: inherit; }
  `,
})
export class TextoIa {
  readonly texto = input.required<string>();
  /** true: só o negrito, para títulos e frases curtas dentro de outro elemento. */
  readonly emLinha = input(false);

  protected readonly blocos = computed(() => blocosDeTexto(this.texto()));
  protected readonly trechos = computed(() => segmentar(this.texto().replace(/\s*\n\s*/g, ' ')));
}
