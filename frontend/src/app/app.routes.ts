import { Routes } from '@angular/router';
import { Metas } from './components/pages/metas/metas';
import { Receitas } from './components/pages/receitas/receitas';
import { Relatorio } from './components/pages/relatorio/relatorio';
import { Despesas } from './components/pages/despesas/despesas';
import { Investimentos } from './components/pages/investimentos/investimentos';

export const routes: Routes = [
  { path: '', redirectTo: 'relatorio', pathMatch: 'full' }, // aba principal
  { path: 'metas', component: Metas },
  { path: 'receitas', component: Receitas },
  { path: 'relatorio', component: Relatorio },
  { path: 'despesas', component: Despesas },
  { path: 'investimentos', component: Investimentos },
];