import { NavLink } from 'react-router-dom';
import { useDrawMoment } from './useDrawMoment';

/** The draw in the company's menu, only where the operation turned it on; on a training's last day it says "Hoje". */
export default function DrawLink({ companyId, to = '/admin/sorteio' }: { companyId?: string; to?: string }) {
  const { on, moment } = useDrawMoment(companyId);
  if (!on) return null;
  return <NavLink className={({ isActive }) => `sidebar-link${isActive ? ' active' : ''}`} to={to}>
    Sorteio{(moment?.kind === 'today' || moment?.kind === 'due') && <span className="ml-auto rounded-full bg-signal px-2 py-0.5 text-[0.6875rem] font-bold text-[#0b241f]">{moment.kind === 'today' ? 'Hoje' : 'Fazer'}</span>}
  </NavLink>;
}
