import { Settings2 } from 'lucide-react';
import type { ReactNode } from 'react';
import { Link } from 'react-router-dom';
import type { RegistryItem } from '@/api';

/** Who coordinates one unit has it fixed where the list would open, with the way to its sectors. */
export default function FixedUnit({ unit, eyebrow, manageHref, className, children }: {
  unit: RegistryItem | null; eyebrow: string; manageHref?: string; className: string;
  /** The face of the place: its icon and name. */
  children: ReactNode;
}) {
  return <div aria-label={`${eyebrow}: ${unit?.name ?? 'nenhuma'}`} className={className} role="group" title={unit?.name}>
    {children}
    {manageHref && unit && <Link aria-label={`Setores de ${unit.name}`} title="Setores da unidade" to={manageHref}
      className="-mr-1 grid size-7 shrink-0 place-items-center rounded-md text-muted-foreground transition-colors hover:bg-accent hover:text-primary focus-visible:outline-2 focus-visible:outline-ring">
      <Settings2 aria-hidden="true" className="size-4" />
    </Link>}
  </div>;
}
