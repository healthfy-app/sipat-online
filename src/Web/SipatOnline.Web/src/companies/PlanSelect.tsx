import { Check, ChevronDown } from 'lucide-react';
import { useState } from 'react';
import type { CompanyPlan } from '@/api';
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuTrigger } from '@/components/ui/dropdown-menu';
import { cn } from '@/lib/utils';
import { planInfo, planOptions } from '@/plans/planCatalog';

export function PlanBadge({ plan, className }: { plan: string; className?: string }) {
  const info = planInfo(plan);
  const Icon = info.icon;
  return <span className={cn('inline-flex items-center gap-1.5 rounded-full px-2.5 py-0.5 text-xs font-semibold', className)} style={{ backgroundColor: info.tint, color: info.ink }}>
    <Icon aria-hidden="true" className="size-3.5" />{info.label}
  </span>;
}

/** The plan as a pick list: each option shows its medal, its name and what it adds. */
export default function PlanSelect({ value, onChange, disabled, id, label = 'Plano' }: {
  value: CompanyPlan; onChange: (plan: CompanyPlan) => void; disabled?: boolean; id?: string; label?: string;
}) {
  const [open, setOpen] = useState(false);
  const current = planInfo(value);
  const CurrentIcon = current.icon;
  return <DropdownMenu onOpenChange={setOpen} open={open}>
    <DropdownMenuTrigger asChild>
      <button aria-expanded={open} aria-haspopup="listbox" aria-label={`${label}: ${current.label}`} className="flex min-h-14 w-full items-center gap-3 rounded-xl border border-input bg-background px-3 py-2 text-left transition-colors hover:border-primary focus-visible:outline-2 focus-visible:outline-ring disabled:opacity-60"
        disabled={disabled} id={id} role="combobox" type="button">
        <span aria-hidden="true" className="grid size-10 shrink-0 place-items-center rounded-lg" style={{ backgroundColor: current.tint, color: current.ink }}><CurrentIcon className="size-5" /></span>
        <span className="grid min-w-0 flex-1">
          <strong className="text-sm">{current.label}</strong>
          <span className="truncate text-xs text-muted-foreground">{current.summary}</span>
        </span>
        <ChevronDown aria-hidden="true" className={cn('size-4 shrink-0 text-muted-foreground transition-transform', open && 'rotate-180')} />
      </button>
    </DropdownMenuTrigger>
    <DropdownMenuContent align="start" className="w-[min(32rem,calc(100vw-2rem))] p-1.5" role="listbox">
      {planOptions.map(option => {
        const Icon = option.icon;
        const selected = option.id === value;
        return <DropdownMenuItem aria-selected={selected} className="flex items-center gap-3 rounded-lg px-2.5 py-2" key={option.id} onSelect={() => onChange(option.id)} role="option">
          <span aria-hidden="true" className="grid size-10 shrink-0 place-items-center rounded-lg" style={{ backgroundColor: option.tint, color: option.ink }}><Icon className="size-5" /></span>
          <span className="grid min-w-0 flex-1">
            <strong className="text-sm">{option.label}</strong>
            <span className="text-xs whitespace-normal text-muted-foreground">{option.summary}</span>
          </span>
          {selected && <Check aria-hidden="true" className="size-4 shrink-0 text-primary" />}
        </DropdownMenuItem>;
      })}
    </DropdownMenuContent>
  </DropdownMenu>;
}
