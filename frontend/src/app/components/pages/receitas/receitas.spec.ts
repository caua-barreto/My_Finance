import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Receitas } from './receitas';

describe('Receitas', () => {
  let fixture: ComponentFixture<Receitas>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [Receitas],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();

    fixture = TestBed.createComponent(Receitas);
    await fixture.whenStable();
  });

  it('mostra o botão para adicionar receita', () => {
    const botoes = [...(fixture.nativeElement as HTMLElement).querySelectorAll('button')].map((b) => b.textContent ?? '');
    expect(botoes.some((t) => /adicionar receita/i.test(t))).toBe(true);
  });
});
