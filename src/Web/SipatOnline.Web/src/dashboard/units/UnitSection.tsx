import { groupLabels } from './unitGroups';
import UnitBoard from './UnitBoard';
import type { ComponentProps } from 'react';
import type { Standing } from '@/dashboard/whereAreThey';

type Board = ComponentProps<typeof UnitBoard>;

/** How each unit is doing: only when someone is in one, since a company with no unit in use has nothing to compare. */
export default function UnitSection({ standing, unitRows, coordinators, onError, onPlaced }: {
  standing: Standing | null; unitRows: Board['unitRows']; coordinators: Board['coordinators']; onError: Board['onError']; onPlaced: Board['onPlaced'];
}) {
  if (standing?.phase === 'before' || !unitRows.some(row => row.unitId !== null)) return null;
  const labels = standing ? groupLabels(standing) : { ok: 'Concluíram', behind: 'Em andamento', 'not-started': 'Não começaram' };
  return <UnitBoard coordinators={coordinators} labels={labels} onError={onError} onPlaced={onPlaced} pendingColumn={standing ? 'Pendentes' : labels.behind} unitRows={unitRows} />;
}
