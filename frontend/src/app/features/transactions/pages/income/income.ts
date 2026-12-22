import { Component } from '@angular/core';
import { PainelTransacoes } from '../../components/transactions-panel/transactions-panel';

// A página só escolhe o tipo: toda a lógica está no PainelTransacoes.
@Component({
  imports: [PainelTransacoes],
  selector: 'app-receitas',
  styleUrl: './income.css',
  templateUrl: './income.html',
})
export class Receitas {}
