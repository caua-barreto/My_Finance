import { Component, signal } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import {BarraCima} from './components/barra-cima/barra-cima';
import { Rodape } from './components/rodape/rodape';

@Component({
  imports: [RouterOutlet, BarraCima, Rodape],
  selector: 'app-root',
  styleUrl: './app.css',
  templateUrl: './app.html',
})
export class App {
  protected readonly title = signal('myfinance-web');
}
