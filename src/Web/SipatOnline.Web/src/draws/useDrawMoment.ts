import { useEffect, useState } from 'react';
import { inCompany, listDrawTrainings } from '@/api';
import { DRAW_CHANGED, drawMoment, type DrawMoment } from './drawWords';

/**
 * Whether the company has the draw on and where its trainings stand for it (the operation names the company it looks
 * at). A company without the draw answers with a refusal, and nothing shows. Turned on or off on the Funcionalidades
 * page, it is asked again at once, so the menu follows without reloading.
 */
export function useDrawMoment(companyId?: string): { on: boolean; moment: DrawMoment | null } {
  const [state, setState] = useState<{ on: boolean; moment: DrawMoment | null }>({ on: false, moment: null });
  useEffect(() => {
    let current = true;
    const ask = () => {
      Promise.resolve().then(() => (companyId ? inCompany(companyId, listDrawTrainings) : listDrawTrainings()))
        .then(trainings => { if (current) setState({ on: Array.isArray(trainings), moment: Array.isArray(trainings) ? drawMoment(trainings) : null }); },
          () => { if (current) setState({ on: false, moment: null }); });
    };
    ask();
    window.addEventListener(DRAW_CHANGED, ask);
    return () => { current = false; window.removeEventListener(DRAW_CHANGED, ask); };
  }, [companyId]);
  return state;
}
