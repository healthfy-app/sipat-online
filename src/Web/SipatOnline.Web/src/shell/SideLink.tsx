import type { LucideIcon } from 'lucide-react';
import { useContext, type ReactNode } from 'react';
import { NavLink } from 'react-router-dom';
import { cn } from '@/lib/utils';
import { MenuPlace } from './menuPlace';
import { sideLinkLook } from './sideLinkLook';

/**
 * One line of the side menu: its picture, its name and, at the end, what waits there (a count, a lock, "Hoje").
 * A line under another (`icon` left out) hangs from it without a picture of its own.
 */
export function SideLink({ to, icon: Icon, children, trail, end, active }: {
  to: string;
  icon?: LucideIcon;
  children: ReactNode;
  trail?: ReactNode;
  end?: boolean;
  /** Lit by something other than its own address (a page with tabs of other addresses). */
  active?: boolean;
}) {
  const place = useContext(MenuPlace);
  // data-side-link tells a line of the menu from the other links of the bar, and data-lit says which one is on
  return <NavLink className={({ isActive }) => cn('gap-2.5', sideLinkLook(place, active ?? isActive, !Icon))} data-side-link
    data-lit={active || undefined} end={end} to={to}>
    {Icon && <Icon aria-hidden="true" className="size-[1.125rem] shrink-0" strokeWidth={1.9} />}
    <span className="min-w-0 truncate">{children}</span>
    {trail}
  </NavLink>;
}

/** The name of a group of lines; the first group of the menu needs no room above it. */
export function SideGroup({ children }: { children: ReactNode }) {
  const place = useContext(MenuPlace);
  return <p className={cn('mt-4 text-[11px] font-semibold tracking-[0.08em] first:mt-0', place === 'bar' ? 'mx-[8px] mb-[4px] text-(--admin-muted)' : 'mx-2 mb-1 text-muted-foreground')}>{children}</p>;
}
