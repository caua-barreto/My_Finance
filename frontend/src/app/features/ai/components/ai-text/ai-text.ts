// =====================================================================
// AI TEXT (texto da IA)
//
// O QUE FAZ: mostra um texto escrito pela IA com a formatação que ela usa.
//              **negrito**      → <strong>
//              linhas "- item"  → lista
// USADO POR: analysis-block, overview e goals
//
// Sem innerHTML: o texto vira elementos do Angular, então nada que a IA
// escreva é interpretado como HTML.
//
// Uso:  <app-texto-ia [text]="message.text" />
//       <app-texto-ia [text]="insight.text" [inline]="true" />  (só negrito, sem parágrafos)
// =====================================================================

import { Component, computed, input } from '@angular/core';
import { parseBold, parseTextBlocks } from './ai-text-format';

@Component({
  selector: 'app-texto-ia',
  template: `
    @if (inline()) {
      @for (s of segments(); track $index) {@if (s.bold) {<strong>{{ s.text }}</strong>} @else {{{ s.text }}}}
    } @else {
      @for (b of blocks(); track $index) {
        @if (b.type === 'list') {
          <ul>
            @for (item of b.items; track $index) {
              <li>@for (s of item; track $index) {@if (s.bold) {<strong>{{ s.text }}</strong>} @else {{{ s.text }}}}</li>
            }
          </ul>
        } @else {
          <p>@for (s of b.segments; track $index) {@if (s.bold) {<strong>{{ s.text }}</strong>} @else {{{ s.text }}}}</p>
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
export class AiText {
  readonly text = input.required<string>();
  /** true: só o negrito, para títulos e frases curtas dentro de outro elemento. */
  readonly inline = input(false);

  protected readonly blocks = computed(() => parseTextBlocks(this.text()));
  protected readonly segments = computed(() => parseBold(this.text().replace(/\s*\n\s*/g, ' ')));
}
