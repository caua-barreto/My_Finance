// =====================================================================
// ROUTES (endereços das abas)
//
// As URLs ficam em português porque aparecem na barra do navegador e
// podem estar nos favoritos de alguém.
// =====================================================================

import { Routes } from '@angular/router';
import { Goals } from './features/goals/goals';
import { Investments } from './features/investments/investments';
import { Overview } from './features/overview/overview';
import { Expenses } from './features/transactions/pages/expenses/expenses';
import { Income } from './features/transactions/pages/income/income';

export const routes: Routes = [
  { path: '', redirectTo: 'relatorio', pathMatch: 'full' }, // aba principal
  { path: 'metas', component: Goals },
  { path: 'receitas', component: Income },
  { path: 'relatorio', component: Overview },
  { path: 'despesas', component: Expenses },
  { path: 'investimentos', component: Investments },
];
