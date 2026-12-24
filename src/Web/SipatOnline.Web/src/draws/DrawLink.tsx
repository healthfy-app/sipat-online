import { Gift } from 'lucide-react';
import { SideLink } from '@/shell/SideLink';
import { useDrawMoment } from './useDrawMoment';

/** The draw in the company's menu, only where the operation turned it on; on a training's last day it says "Hoje". */
export default function DrawLink({ companyId, to = '/admin/sorteio' }: { companyId?: string; to?: string }) {
  const { on, moment } = useDrawMoment(companyId);
  if (!on) return null;
  return <SideLink icon={Gift} to={to}
    trail={(moment?.kind === 'today' || moment?.kind === 'due') && <span className="ml-auto rounded-full bg-signal px-2 py-0.5 text-[0.6875rem] font-bold text-forest-deep">{moment.kind === 'today' ? 'Hoje' : 'Fazer'}</span>}>
    Sorteio
  </SideLink>;
}
