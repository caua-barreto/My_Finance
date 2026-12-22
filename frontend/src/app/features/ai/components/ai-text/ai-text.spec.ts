import { TestBed } from '@angular/core/testing';
import { analiseValida, blocosDeTexto, segmentar } from '../../models/ai.model';
import { TextoIa } from './ai-text';

function renderizar(texto: string, emLinha = false): HTMLElement {
  const fixture = TestBed.createComponent(TextoIa);
  fixture.componentRef.setInput('texto', texto);
  fixture.componentRef.setInput('emLinha', emLinha);
  fixture.detectChanges();
  return fixture.nativeElement as HTMLElement;
}

describe('TextoIa', () => {
  it('mostra negrito sem os asteriscos', () => {
    const el = renderizar('A Selic está em **13,8% ao ano**.', true);
    expect(el.textContent).toBe('A Selic está em 13,8% ao ano.');
    expect(el.querySelector('strong')?.textContent).toBe('13,8% ao ano');
  });

  it('transforma linhas com "- " em lista', () => {
    const el = renderizar('Os maiores:\n- **Mercado** R$ 960\n- Lazer R$ 131');
    expect(el.querySelector('p')?.textContent).toBe('Os maiores:');
    expect(el.querySelectorAll('li').length).toBe(2);
    expect(el.querySelector('li strong')?.textContent).toBe('Mercado');
  });

  it('não interpreta HTML vindo da IA', () => {
    const el = renderizar('<img src=x onerror=alert(1)> oi');
    expect(el.querySelector('img')).toBeNull();
    expect(el.textContent).toContain('<img');
  });
});

describe('texto da IA', () => {
  it('ignora "**" sem par', () => {
    expect(segmentar('**Ritmo: 19% acima')).toEqual([{ texto: 'Ritmo: 19% acima', forte: false }]);
  });

  it('separa parágrafos e listas', () => {
    expect(blocosDeTexto('Oi\n\n- a\n- b\nFim').map((b) => b.tipo)).toEqual(['paragrafo', 'lista', 'paragrafo']);
  });

  it('trata análise salva no formato antigo como inexistente', () => {
    expect(analiseValida({ paragrafos: ['x'] })).toBe(false);
    expect(analiseValida({ topicos: ['x'] })).toBe(true);
  });
});
