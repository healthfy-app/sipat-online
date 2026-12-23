import type { LucideIcon } from 'lucide-react';
import { CountUp } from '@/components/ui/count-up';

export default function Summary({ icon: Icon, label, value, suffix = '', note }: { icon: LucideIcon; label: string; value: number; suffix?: string; note: string }) {
  return <article className="grid gap-1 rounded-lg bg-card p-5 shadow-card">
    <span className="flex items-center gap-2 text-[0.8125rem] font-medium text-muted-foreground"><Icon aria-hidden="true" className="size-4 text-primary" />{label}</span>
    <strong className="text-[1.75rem] leading-tight font-semibold tracking-tight tabular-nums"><CountUp value={value} />{suffix}</strong>
    <span className="text-xs text-muted-foreground">{note}</span>
  </article>;
}
