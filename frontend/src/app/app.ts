import { Component, signal } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import {BarraCima} from './layout/top-bar/top-bar';
import { Rodape } from './layout/footer/footer';

@Component({
  imports: [RouterOutlet, BarraCima, Rodape],
  selector: 'app-root',
  styleUrl: './app.css',
  templateUrl: './app.html',
})
export class App {
  protected readonly title = signal('myfinance-web');
}
