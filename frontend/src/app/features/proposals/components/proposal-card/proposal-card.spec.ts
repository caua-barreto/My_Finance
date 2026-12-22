import { TestBed } from '@angular/core/testing';
import { ChatProposal } from '../../models/proposal.model';
import { ProposalCard } from './proposal-card';

function render(proposal: ChatProposal) {
  const fixture = TestBed.createComponent(ProposalCard);
  fixture.componentRef.setInput('proposal', proposal);
  fixture.detectChanges();
  return fixture;
}

describe('ProposalCard', () => {
  const newProposal: ChatProposal = {
    action: 'criar', entity: 'transacao', state: 'pendente', reason: 'Você disse que gastou ontem',
    transaction: { description: 'iFood', amount: 45, date: '2026-12-18T00:00:00', type: 2, category: 'Alimentação fora' },
  };

  it('mostra a proposta e avisa quando a pessoa confirma ou descarta', () => {
    const fixture = render(newProposal);
    const el: HTMLElement = fixture.nativeElement;
    const events: string[] = [];
    fixture.componentInstance.confirm.subscribe(() => events.push('confirm'));
    fixture.componentInstance.discard.subscribe(() => events.push('discard'));

    expect(el.querySelector('.titulo')?.textContent).toContain('Adicionar despesa');
    expect(el.querySelector('.detalhe')?.textContent?.replace(/\s/g, ' ')).toContain('R$ 45,00');
    const [discard, confirm] = el.querySelectorAll('button');
    confirm.click();
    discard.click();
    expect(events).toEqual(['confirm', 'discard']);
  });

  it('exclusão usa o botão de perigo e, depois de confirmada, não mostra botões', () => {
    const deletion = render({ action: 'excluir', entity: 'transacao', id: 7, state: 'pendente', transaction: { description: 'iFood' } });
    expect(deletion.nativeElement.querySelector('.botao.perigo')?.textContent).toContain('Excluir');

    const done = render({ ...newProposal, state: 'confirmada' });
    expect(done.nativeElement.querySelector('button')).toBeNull();
    expect(done.nativeElement.textContent).toContain('Salvo');
  });
});
