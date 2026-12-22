// =====================================================================
// EXPENSES PAGE (aba Despesas)
//
// A página só escolhe o lado: toda a lógica está no TransactionsPanel.
// =====================================================================

import { Component } from '@angular/core';
import { TransactionsPanel } from '../../components/transactions-panel/transactions-panel';

@Component({
  imports: [TransactionsPanel],
  selector: 'app-expenses',
  styleUrl: './expenses.css',
  templateUrl: './expenses.html',
})
export class Expenses {}
