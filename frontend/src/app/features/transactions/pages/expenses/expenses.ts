import { Component } from '@angular/core';
import { PainelTransacoes } from '../../components/transactions-panel/transactions-panel';

// A página só escolhe o tipo: toda a lógica está no PainelTransacoes.
@Component({
  imports: [PainelTransacoes],
  selector: 'app-despesas',
  styleUrl: './expenses.css',
  templateUrl: './expenses.html',
})
export class Despesas {}
