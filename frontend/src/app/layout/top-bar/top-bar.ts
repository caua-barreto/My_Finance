// =====================================================================
// TOP BAR (barra do topo)
//
// O QUE FAZ: logo e menu das abas. No celular o menu vira uma barra fixa
//            no rodapé da tela (só CSS).
// USADO POR: app
// =====================================================================

import { Component } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';

interface Tab {
  route: string;
  name: string;
  shortName?: string; // nome na barra do celular, quando o completo não cabe
  icon: string; // caminho SVG desenhado num quadro de 24x24
}

/** Abas na ordem em que aparecem. O resumo vem primeiro: é a aba principal. */
const TABS: Tab[] = [
  { route: '/relatorio', name: 'Resumo', icon: 'M4 20V10M10 20V4M16 20v-7M21 20H3' },
  { route: '/receitas', name: 'Receitas', icon: 'M12 19V5m0 0-6 6m6-6 6 6' },
  { route: '/despesas', name: 'Despesas', icon: 'M12 5v14m0 0 6-6m-6 6-6-6' },
  { route: '/metas', name: 'Metas', icon: 'M12 21a9 9 0 1 0 0-18 9 9 0 0 0 0 18Zm0-5a4 4 0 1 0 0-8 4 4 0 0 0 0 8Zm0-3.5a.5.5 0 1 0 0-1 .5.5 0 0 0 0 1Z' },
  { route: '/investimentos', name: 'Investimentos', shortName: 'Investir', icon: 'M3 17l6-6 4 4 8-8m0 0h-5m5 0v5' },
];

@Component({
  imports: [RouterLink, RouterLinkActive],
  selector: 'app-barra-cima',
  styleUrl: './top-bar.css',
  templateUrl: './top-bar.html',
})
export class TopBar {
  protected readonly tabs = TABS;
}
