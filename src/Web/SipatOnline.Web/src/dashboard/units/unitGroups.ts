import type { UnitGroup } from './byUnit';
import { statusColors } from '@/dashboard/statusColors';
import type { Standing } from '@/dashboard/whereAreThey';

// how a person is today in the training on screen; the three add up to everyone who receives it
export const groupColors: Record<UnitGroup, string> = { ok: statusColors.completed, behind: statusColors['in-progress'], 'not-started': statusColors['not-started'] };
export const groupOrder: readonly UnitGroup[] = ['ok', 'behind', 'not-started'];
/** While days are still to open, who did every open day is up to date; once all are open, only who finished is. */
export const groupLabels = (standing: Standing): Record<UnitGroup, string> =>
  ({ ok: standing.phase === 'open' ? 'Concluíram' : 'Em dia', behind: 'Com dia pendente', 'not-started': 'Não começaram' });
export const peopleOf = (standing: Standing, group: UnitGroup) =>
  (group === 'ok' ? standing.upToDate : group === 'behind' ? standing.behind : standing.notStarted);
