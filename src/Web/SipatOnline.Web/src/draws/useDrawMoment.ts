import { useEffect, useState } from 'react';
import { inCompany, listDrawTrainings } from '@/api';
import { drawMoment, type DrawMoment } from './drawWords';

/**
 * Whether the company has the draw on and where its trainings stand for it (the operation names the company it looks
 * at). A company without the draw answers with a refusal, and nothing shows.
 */
export function useDrawMoment(companyId?: string): { on: boolean; moment: DrawMoment | null } {
  const [state, setState] = useState<{ on: boolean; moment: DrawMoment | null }>({ on: false, moment: null });
  useEffect(() => {
    let current = true;
    Promise.resolve().then(() => (companyId ? inCompany(companyId, listDrawTrainings) : listDrawTrainings()))
      .then(trainings => { if (current) setState({ on: true, moment: drawMoment(trainings) }); }, () => undefined);
    return () => { current = false; };
  }, [companyId]);
  return state;
}
