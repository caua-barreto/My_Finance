import { ComponentFixture, TestBed } from '@angular/core/testing';
import { BarraCima } from './barra-cima';

describe('BarraCima', () => {
  let component: BarraCima;
  let fixture: ComponentFixture<BarraCima>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [BarraCima],
    }).compileComponents();

    fixture = TestBed.createComponent(BarraCima);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
