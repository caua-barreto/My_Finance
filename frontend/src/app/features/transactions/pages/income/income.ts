// =====================================================================
// INCOME PAGE (aba Receitas)
//
// A página só escolhe o lado: toda a lógica está no TransactionsPanel.
// =====================================================================

import { Component } from '@angular/core';
import { TransactionsPanel } from '../../components/transactions-panel/transactions-panel';

@Component({
  imports: [TransactionsPanel],
  selector: 'app-receitas',
  styleUrl: './income.css',
  templateUrl: './income.html',
})
export class Income {}
