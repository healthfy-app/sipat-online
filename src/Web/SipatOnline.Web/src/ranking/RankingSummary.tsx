import type { LucideIcon } from 'lucide-react';
import { CountUp } from '@/components/ui/count-up';
import { DrillBox } from '@/drill/DrillBox';
import { cn } from '@/lib/utils';

export default function Summary({ icon: Icon, label, value, suffix = '', note, onOpen }: {
  icon: LucideIcon; label: string; value: number; suffix?: string; note: string; /** Opens who is in the number; none where nobody is. */ onOpen?: () => void;
}) {
  return <article className="relative grid gap-1 rounded-lg bg-card p-5 shadow-card">
    <span className="flex items-center gap-2 text-[0.8125rem] font-medium text-muted-foreground"><Icon aria-hidden="true" className="size-4 text-primary" />{label}</span>
    <strong className={cn('text-[1.75rem] leading-tight font-semibold tracking-tight tabular-nums', onOpen && 'text-primary')}>
      <CountUp value={value} />{suffix}{onOpen && <DrillBox label={label} onOpen={onOpen} />}
    </strong>
    <span className="text-xs text-muted-foreground">{note}</span>
  </article>;
}
