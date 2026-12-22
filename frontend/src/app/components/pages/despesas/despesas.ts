import { Component } from '@angular/core';
import { PainelTransacoes } from '../../transacoes/painel-transacoes/painel-transacoes';

// A página só escolhe o tipo: toda a lógica está no PainelTransacoes.
@Component({
  imports: [PainelTransacoes],
  selector: 'app-despesas',
  styleUrl: './despesas.css',
  templateUrl: './despesas.html',
})
export class Despesas {}
