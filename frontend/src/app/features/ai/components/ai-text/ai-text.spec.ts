import { TestBed } from '@angular/core/testing';
import { FinancialAnalysisDto } from '../../data/analysis.dto';
import { toAnalysis } from '../../data/analysis.mapper';
import { isValidAnalysis } from '../../models/analysis.model';
import { AiText } from './ai-text';
import { parseBold, parseTextBlocks } from './ai-text-format';

function render(text: string, inline = false): HTMLElement {
  const fixture = TestBed.createComponent(AiText);
  fixture.componentRef.setInput('text', text);
  fixture.componentRef.setInput('inline', inline);
  fixture.detectChanges();
  return fixture.nativeElement as HTMLElement;
}

describe('AiText', () => {
  it('mostra negrito sem os asteriscos', () => {
    const el = render('A Selic está em **13,8% ao ano**.', true);
    expect(el.textContent).toBe('A Selic está em 13,8% ao ano.');
    expect(el.querySelector('strong')?.textContent).toBe('13,8% ao ano');
  });

  it('transforma linhas com "- " em lista', () => {
    const el = render('Os maiores:\n- **Mercado** R$ 960\n- Lazer R$ 131');
    expect(el.querySelector('p')?.textContent).toBe('Os maiores:');
    expect(el.querySelectorAll('li').length).toBe(2);
    expect(el.querySelector('li strong')?.textContent).toBe('Mercado');
  });

  it('não interpreta HTML vindo da IA', () => {
    const el = render('<img src=x onerror=alert(1)> oi');
    expect(el.querySelector('img')).toBeNull();
    expect(el.textContent).toContain('<img');
  });
});

describe('texto da IA', () => {
  it('ignora "**" sem par', () => {
    expect(parseBold('**Ritmo: 19% acima')).toEqual([{ text: 'Ritmo: 19% acima', bold: false }]);
  });

  it('separa parágrafos e listas', () => {
    expect(parseTextBlocks('Oi\n\n- a\n- b\nFim').map((b) => b.type)).toEqual(['paragraph', 'list', 'paragraph']);
  });

  it('trata análise salva no formato antigo como inexistente', () => {
    const readFromStorage = (dto: object) => toAnalysis(dto as FinancialAnalysisDto);
    expect(isValidAnalysis(readFromStorage({ paragrafos: ['x'] }))).toBe(false);
    expect(isValidAnalysis(readFromStorage({ topicos: ['x'] }))).toBe(true);
  });
});
