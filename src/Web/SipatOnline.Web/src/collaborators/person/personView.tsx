import type { DrillView } from '@/drill/DrillPanel';
import PersonDetail from './PersonDetail';
import { loginLine } from './personStep';

/**
 * One person on the panel. `known`: their name and login, when the page has them; without them the panel says them once
 * they are read. `trainingId`: only what they made of it. `companyId`: whose they are, for the operation outside the company.
 */
export const personView = (id: string, { known, trainingId = null, companyId }: {
  known?: { displayName: string; loginIdentifier: string }; trainingId?: string | null; companyId?: string;
} = {}): DrillView => ({
  title: known?.displayName ?? 'Colaborador', named: !!known, description: known && loginLine(known.loginIdentifier),
  body: <PersonDetail companyId={companyId} id={id} trainingId={trainingId} />,
});
