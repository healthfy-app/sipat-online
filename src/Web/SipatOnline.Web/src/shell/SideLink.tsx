import type { LucideIcon } from 'lucide-react';
import type { ReactNode } from 'react';
import { NavLink } from 'react-router-dom';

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
  return <NavLink className={({ isActive }) => `sidebar-link gap-2.5${Icon ? '' : ' min-h-8! text-[0.8125rem]!'}${(active ?? isActive) ? ' active' : ''}`} end={end} to={to}>
    {Icon && <Icon aria-hidden="true" className="size-[1.125rem] shrink-0" strokeWidth={1.9} />}
    <span className="min-w-0 truncate">{children}</span>
    {trail}
  </NavLink>;
}

/** The name of a group of lines; the first group of the menu needs no room above it. */
export function SideGroup({ children }: { children: ReactNode }) {
  return <p className="sidebar-label mt-4! first:mt-0!">{children}</p>;
}
