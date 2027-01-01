import type { DrillView } from '@/drill/DrillPanel';
import PersonDetail from './PersonDetail';
import { loginLine } from './personStep';

/**
 * One person on the panel, by what their step says (`personStep`). `known`: their name and login, when the page has them;
 * without them the panel says them once they are read. `trainingId`: only what they made of it. `companyId`: whose they
 * are, on a page outside the company that is of it alone.
 */
export function personView(about: string, { known, trainingId = null, companyId }: {
  known?: { displayName: string; loginIdentifier: string }; trainingId?: string | null; companyId?: string;
} = {}): DrillView {
  const [id, itsCompany] = about.split('_');
  return {
    title: known?.displayName ?? 'Colaborador', named: !!known, description: known && loginLine(known.loginIdentifier),
    body: <PersonDetail companyId={itsCompany ?? companyId} id={id} trainingId={trainingId} />,
  };
}
