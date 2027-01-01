import { groupLabels } from './unitGroups';
import UnitBoard from './UnitBoard';
import type { ComponentProps } from 'react';
import type { Standing } from '@/dashboard/whereAreThey';

/** How each unit is doing: only when someone is in one, since a company with no unit in use has nothing to compare. */
export default function UnitSection({ standing, ...board }: Omit<ComponentProps<typeof UnitBoard>, 'labels'> & { standing: Standing | null }) {
  if (standing?.phase === 'before' || !board.unitRows.some(row => row.unitId !== null)) return null;
  return <UnitBoard {...board} labels={groupLabels(standing)} />;
}
