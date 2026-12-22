import { monthKeyFromNow } from '../../../shared/date.utils';
import { Goal } from '../models/goal.model';

/** Metas iniciais, usadas só na primeira visita (depois valem as salvas). */
export function sampleGoals(): Goal[] {
  return [
    { id: 1, name: 'Reserva de emergência', target: 30000, saved: 21400, deadline: monthKeyFromNow(8), source: 'manual' },
    { id: 2, name: 'Viagem para o Chile', target: 9000, saved: 3150, deadline: monthKeyFromNow(10), source: 'manual' },
    { id: 3, name: 'Notebook novo', target: 7500, saved: 7500, deadline: monthKeyFromNow(1), source: 'manual' },
    { id: 4, name: 'Entrada do apartamento', target: 80000, saved: 12600, deadline: monthKeyFromNow(36), source: 'manual' },
  ];
}
