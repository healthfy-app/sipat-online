import { NavLink } from 'react-router-dom';
import { cn } from '@/lib/utils';

const tab = ({ isActive }: { isActive: boolean }) => cn(
  'relative inline-flex shrink-0 items-center pb-3 pt-2.5 text-[0.9375rem] font-medium no-underline transition-colors hover:text-foreground',
  'after:absolute after:inset-x-0 after:-bottom-px after:h-0.5 after:rounded-t-sm after:bg-primary after:content-[""]',
  'focus-visible:rounded-sm focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring',
  isActive ? 'text-foreground after:scale-x-100' : 'text-muted-foreground after:scale-x-0');

/** The likes and the comments of a company are two pages with an address each, side by side under one item of the menu. */
export function ReactionTabs({ companyId }: { companyId: string }) {
  const base = `/platform/companies/${companyId}`;
  return <nav aria-label="Curtidas e comentários" className="mb-5 flex gap-6 border-b border-border">
    <NavLink className={tab} to={`${base}/curtidas`}>Curtidas</NavLink>
    <NavLink className={tab} to={`${base}/comentarios`}>Comentários</NavLink>
  </nav>;
}
