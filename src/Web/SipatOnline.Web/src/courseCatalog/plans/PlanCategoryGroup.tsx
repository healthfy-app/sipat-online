import { ChevronDown } from 'lucide-react';
import type { ComponentProps } from 'react';
import { pluralize } from '@/courseEditor/courseFormat';
import { cn } from '@/lib/utils';
import PlanCourseRow from './PlanCourseRow';

/** The treinamentos of one category, under a heading that folds them away. */
export default function PlanCategoryGroup({ group, open, searching, onFold, busy, companies, excluded, onGiveTo, onToggle }: {
  group: { name: string; items: ComponentProps<typeof PlanCourseRow>['course'][] };
  open: boolean;
  /** A search opens every category, so there is nothing to fold. */
  searching: boolean;
  onFold: () => void;
} & Omit<ComponentProps<typeof PlanCourseRow>, 'course'>) {
  return (
    <div aria-label={group.name || 'Treinamentos'} data-no-translate={group.name ? 'hints' : undefined} role="group">
      {group.name && <h3 className="m-0">
        <button aria-expanded={open} className={cn('flex w-full cursor-pointer items-center gap-2 px-4 text-left text-sm font-bold text-foreground hover:bg-muted/25',
          'focus-visible:outline-2 focus-visible:-outline-offset-2 focus-visible:outline-ring',
          open ? 'pt-5 pb-1.5' : 'border-b border-border py-3.5')}
          disabled={searching} onClick={onFold} type="button">
          <ChevronDown aria-hidden="true" className={cn('size-4 shrink-0 text-muted-foreground transition-transform duration-150', !open && '-rotate-90')} />
          <span data-no-translate>{group.name}</span>
          <span className="text-xs font-normal text-muted-foreground">{pluralize(group.items.length, 'treinamento', 'treinamentos')}</span>
        </button>
      </h3>}
      {open && <ul className="m-0 list-none p-0">
        {group.items.map(course => <PlanCourseRow busy={busy} companies={companies} course={course} excluded={excluded} key={course.id} onGiveTo={onGiveTo} onToggle={onToggle} />)}
      </ul>}
    </div>
  );
}
