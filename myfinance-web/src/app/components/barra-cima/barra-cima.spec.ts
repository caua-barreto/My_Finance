import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { BarraCima } from './barra-cima';

describe('BarraCima', () => {
  let component: BarraCima;
  let fixture: ComponentFixture<BarraCima>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [BarraCima],
      providers: [provideRouter([])],
    }).compileComponents();

    fixture = TestBed.createComponent(BarraCima);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
