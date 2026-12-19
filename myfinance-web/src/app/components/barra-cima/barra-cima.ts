import { Component } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';

interface Aba {
  rota: string;
  nome: string;
  curto?: string; // nome na barra do celular, quando o completo não cabe
  icone: string; // caminho SVG desenhado num quadro de 24x24
}

/** Abas na ordem em que aparecem. O resumo vem primeiro: é a aba principal. */
const ABAS: Aba[] = [
  { rota: '/relatorio', nome: 'Resumo', icone: 'M4 20V10M10 20V4M16 20v-7M21 20H3' },
  { rota: '/receitas', nome: 'Receitas', icone: 'M12 19V5m0 0-6 6m6-6 6 6' },
  { rota: '/despesas', nome: 'Despesas', icone: 'M12 5v14m0 0 6-6m-6 6-6-6' },
  { rota: '/metas', nome: 'Metas', icone: 'M12 21a9 9 0 1 0 0-18 9 9 0 0 0 0 18Zm0-5a4 4 0 1 0 0-8 4 4 0 0 0 0 8Zm0-3.5a.5.5 0 1 0 0-1 .5.5 0 0 0 0 1Z' },
  { rota: '/investimentos', nome: 'Investimentos', curto: 'Investir', icone: 'M3 17l6-6 4 4 8-8m0 0h-5m5 0v5' },
];

@Component({
  imports: [RouterLink, RouterLinkActive],
  selector: 'app-barra-cima',
  styleUrl: './barra-cima.css',
  templateUrl: './barra-cima.html',
})
export class BarraCima {
  protected readonly abas = ABAS;
}
