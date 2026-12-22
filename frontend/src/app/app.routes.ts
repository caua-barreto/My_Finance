import { Routes } from '@angular/router';
import { Metas } from './features/goals/goals';
import { Receitas } from './features/transactions/pages/income/income';
import { Relatorio } from './features/overview/overview';
import { Despesas } from './features/transactions/pages/expenses/expenses';
import { Investimentos } from './features/investments/investments';

export const routes: Routes = [
  { path: '', redirectTo: 'relatorio', pathMatch: 'full' }, // aba principal
  { path: 'metas', component: Metas },
  { path: 'receitas', component: Receitas },
  { path: 'relatorio', component: Relatorio },
  { path: 'despesas', component: Despesas },
  { path: 'investimentos', component: Investimentos },
];