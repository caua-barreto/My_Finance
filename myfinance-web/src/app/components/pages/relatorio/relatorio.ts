import { DatePipe, DecimalPipe } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';

const ROTA_INDICADORES = 'http://localhost:5036/api/indicadores';

// mesmo formato que a API devolve
interface Indicadores {
  dolar: number;
  selic: number;
  ipca: number;
  igpm: number;
}

@Component({
  imports: [DatePipe, DecimalPipe],
  selector: 'app-relatorio',
  styleUrl: './relatorio.css',
  templateUrl: './relatorio.html',
})
export class Relatorio {
  private readonly http = inject(HttpClient);

  protected readonly hoje = new Date();
  protected readonly indicadores = signal<Indicadores | null>(null);

  constructor() {
    this.http.get<Indicadores>(ROTA_INDICADORES).subscribe({
      next: (resposta) => this.indicadores.set(resposta),
      error: (erro) => console.error('Falha ao buscar indicadores', erro),
    });
  }
}