import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Income } from './income';

describe('Income', () => {
  let fixture: ComponentFixture<Income>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [Income],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();

    fixture = TestBed.createComponent(Income);
    await fixture.whenStable();
  });

  it('mostra o botão para adicionar receita', () => {
    const buttons = [...(fixture.nativeElement as HTMLElement).querySelectorAll('button')].map((b) => b.textContent ?? '');
    expect(buttons.some((t) => /adicionar receita/i.test(t))).toBe(true);
  });
});
