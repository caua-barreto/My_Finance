import { TestBed } from '@angular/core/testing';
import { PropostaNoChat } from '../../../ai/models/ai.model';
import { CartaoProposta } from './proposal-card';

function montar(proposta: PropostaNoChat) {
  const fixture = TestBed.createComponent(CartaoProposta);
  fixture.componentRef.setInput('proposta', proposta);
  fixture.detectChanges();
  return fixture;
}

describe('CartaoProposta', () => {
  const nova: PropostaNoChat = {
    acao: 'criar', entidade: 'transacao', estado: 'pendente', motivo: 'Você disse que gastou ontem',
    transacao: { descricao: 'iFood', valor: 45, data: '2026-12-18T00:00:00', tipo: 2, categoria: 'Alimentação fora' },
  };

  it('mostra a proposta e avisa quando a pessoa confirma ou descarta', () => {
    const fixture = montar(nova);
    const el: HTMLElement = fixture.nativeElement;
    const eventos: string[] = [];
    fixture.componentInstance.confirmar.subscribe(() => eventos.push('confirmar'));
    fixture.componentInstance.descartar.subscribe(() => eventos.push('descartar'));

    expect(el.querySelector('.titulo')?.textContent).toContain('Adicionar despesa');
    expect(el.querySelector('.detalhe')?.textContent?.replace(/\s/g, ' ')).toContain('R$ 45,00');
    const [descartar, confirmar] = el.querySelectorAll('button');
    confirmar.click();
    descartar.click();
    expect(eventos).toEqual(['confirmar', 'descartar']);
  });

  it('exclusão usa o botão de perigo e, depois de confirmada, não mostra botões', () => {
    const exclusao = montar({ acao: 'excluir', entidade: 'transacao', id: 7, estado: 'pendente', transacao: { descricao: 'iFood' } });
    expect(exclusao.nativeElement.querySelector('.botao.perigo')?.textContent).toContain('Excluir');

    const feita = montar({ ...nova, estado: 'confirmada' });
    expect(feita.nativeElement.querySelector('button')).toBeNull();
    expect(feita.nativeElement.textContent).toContain('Salvo');
  });
});
