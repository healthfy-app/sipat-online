import type { ReactNode } from 'react';
import { Info, type LucideIcon } from 'lucide-react';

/**
 * A card under the lifecycle, in the look of the operation's numbers: a quiet title with its icon, what it counts (if it
 * counts) and its rows. With no rows, a quiet line says why (still reading, could not read, or nothing yet).
 */
export default function LifecycleCard({ label, title, icon: Icon, figure, children, quiet }: {
  /** The name the card is found by, which may say more than its title ("Renovações: 2"). */ label: string;
  title: string; icon: LucideIcon; figure?: ReactNode; children?: ReactNode; quiet?: string | null;
}) {
  return <section aria-label={label} className="grid min-w-0 content-start gap-4 rounded-lg bg-card p-6 shadow-card max-sm:p-4">
    <div className="grid gap-1">
      <h3 className="m-0 flex items-center gap-2 text-[0.8125rem] font-medium text-muted-foreground"><Icon aria-hidden="true" className="size-4 text-primary" />{title}</h3>
      {figure}
    </div>
    {quiet ? <p className="m-0 flex items-center gap-2 rounded-md bg-muted/60 px-3 py-2.5 text-sm text-muted-foreground"><Info aria-hidden="true" className="size-4 shrink-0" />{quiet}</p> : children}
  </section>;
}
