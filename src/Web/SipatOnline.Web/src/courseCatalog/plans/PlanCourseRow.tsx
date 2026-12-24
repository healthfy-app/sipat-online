import { Check, Minus } from 'lucide-react';
import type { CompanyPlan, PlanSubjects, PlatformCompany } from '@/api';
import { pluralize } from '@/courseEditor/courseFormat';
import { cn } from '@/lib/utils';
import { planOf } from '@/plans/offers';
import { planOptions } from '@/plans/planCatalog';
import { rowGrid } from './planRowGrid';

/** One treinamento: whose it is and in which plans it is offered. */
export default function PlanCourseRow({ course, companies, excluded, busy, onGiveTo, onToggle }: {
  course: PlanSubjects['courses'][number];
  companies: PlatformCompany[];
  /** What each plan leaves out. */
  excluded: PlanSubjects['excluded'];
  /** The plan or the treinamento being saved. */
  busy: string;
  onGiveTo: (courseId: string, companyId: string | null) => void;
  onToggle: (target: CompanyPlan, courseId: string) => void;
}) {
  const owner = course.companyId ? companies.find(item => item.id === course.companyId) : undefined;
  return (
    <li className={cn('grid gap-2.5 border-b border-border px-4 py-3.5 hover:bg-muted/25 md:gap-0 md:py-3', rowGrid)}>
      <div className="grid min-w-0 gap-0.5 md:pr-4">
        <strong className="text-sm leading-snug font-semibold" data-no-translate>{course.title}</strong>
        <div className="flex min-w-0 flex-wrap items-center gap-x-1.5 text-xs text-muted-foreground">
          <span>{pluralize(course.videoCount, 'vídeo', 'vídeos')}</span>
          {companies.length > 0 && <>
            <span aria-hidden="true">·</span>
            <select aria-label={`Quem vê o treinamento ${course.title}`}
              // the admin stylesheet sizes every select as a form field; this one is a quiet inline choice
              className="-ml-1 [field-sizing:content] h-6! min-h-0! max-w-full min-w-0 cursor-pointer truncate rounded-md! border! border-transparent! bg-transparent! px-1! text-xs! text-muted-foreground shadow-none! hover:border-border! hover:bg-background! disabled:opacity-60"
              disabled={busy === course.id} onChange={event => onGiveTo(course.id, event.target.value || null)} value={course.companyId ?? ''}>
              <option value="">Para todas as empresas</option>
              {companies.map(company => <option key={company.id} value={company.id}>Vídeos internos de {company.name}</option>)}
            </select>
          </>}
        </div>
      </div>

      {course.companyId
        ? <p className="m-0 rounded-lg bg-muted/60 px-3 py-2 text-xs text-muted-foreground md:col-span-4 md:text-center">
          Só {owner ? <span data-no-translate>{owner.name}</span> : 'a empresa escolhida'}, no plano <strong className="text-foreground">{planOf('videos')}</strong>
        </p>
        : <div className="grid grid-cols-4 gap-1.5 md:contents">
          {planOptions.map(option => {
            const on = !(excluded[option.id] ?? []).includes(course.id);
            return <label className="flex justify-center" key={option.id}>
              <input checked={on} className="peer sr-only" disabled={busy === option.id} onChange={() => onToggle(option.id, course.id)} type="checkbox" />
              {/* "liberado" is the normal state, so it stays quiet; an treinamento taken out of a plan is what the eye should find */}
              <span className={cn(
                'flex h-10 w-full cursor-pointer items-center justify-center rounded-lg border select-none',
                'transition-[transform,background-color,border-color] duration-150 ease-out active:scale-[0.94]',
                'peer-focus-visible:outline-2 peer-focus-visible:outline-offset-2 peer-focus-visible:outline-ring peer-disabled:cursor-wait peer-disabled:opacity-60',
                'md:size-8',
                on ? 'border-transparent bg-primary/10 text-primary hover:bg-primary/15' : 'border-dashed border-muted-foreground/40 bg-background text-muted-foreground/70 hover:border-primary/60',
              )}>
                {on ? <Check aria-hidden="true" className="size-4" strokeWidth={2.75} /> : <Minus aria-hidden="true" className="size-3.5" />}
                <span className="sr-only">{option.label}</span>
                <span className="sr-only" data-no-translate>{` — ${course.title}`}</span>
              </span>
            </label>;
          })}
        </div>}
    </li>
  );
}
