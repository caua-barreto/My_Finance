// =====================================================================
// APP (componente raiz)
//
// Moldura do site: barra do topo, a aba aberta (router-outlet) e o rodapé.
// =====================================================================

import { Component, signal } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { Footer } from './layout/footer/footer';
import { TopBar } from './layout/top-bar/top-bar';

@Component({
  imports: [RouterOutlet, TopBar, Footer],
  selector: 'app-root',
  styleUrl: './app.css',
  templateUrl: './app.html',
})
export class App {
  protected readonly title = signal('myfinance-web');
}
