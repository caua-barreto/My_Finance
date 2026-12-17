import { Component } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';

@Component({
  imports: [RouterLink, RouterLinkActive],
  selector: 'app-barra-cima',
  styleUrl: './barra-cima.css',
  templateUrl: './barra-cima.html',
})
export class BarraCima {
  tituloHeader = "MyFinance HUB"
}
