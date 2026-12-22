/** Um objetivo de economia. */
export interface Goal {
  id: number;
  name: string;
  target: number;
  saved: number;
  deadline: string; // 'AAAA-MM'
  source: 'manual' | 'ia'; // quem criou: o usuário ou uma sugestão aceita da IA
}
