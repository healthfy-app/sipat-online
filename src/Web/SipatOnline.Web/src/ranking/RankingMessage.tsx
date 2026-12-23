import { Trophy } from 'lucide-react';
import type { ReactNode } from 'react';
import { Sparkle } from '@/components/ui/sparkle';
import { cn } from '@/lib/utils';

export function RankingMessage({ title, text, action, icon = false }: { title: string; text: string; action?: ReactNode; icon?: boolean }) {
  return <div className="grid justify-items-center gap-3 rounded-3xl bg-white/8 px-6 py-12 text-center ring-1 ring-white/12 ring-inset" role="status">
    {icon && <span aria-hidden="true" className="relative mb-1 grid size-16 place-items-center rounded-full bg-signal text-[#3b2a00]">
      <Trophy className="size-7" />
      <Sparkle className="absolute -top-2 -right-3 size-3.5 text-signal opacity-0 motion-safe:animate-twinkle" />
      <Sparkle className="absolute bottom-0 -left-4 size-2.5 text-white opacity-0 motion-safe:animate-twinkle [animation-delay:1100ms]" />
    </span>}
    <h2 className="m-0 font-display text-xl font-bold text-white">{title}</h2>
    <p className="m-0 max-w-md text-[0.9375rem] text-white/75">{text}</p>
    {action}
  </div>;
}

export function RankingSkeleton() {
  return <div aria-hidden="true" className="grid gap-5">
    <div className="grid grid-cols-[1fr_1.12fr_1fr] items-end gap-3 pt-8">
      {['h-36', 'h-44', 'h-32'].map(height => <div className={cn('animate-pulse rounded-t-2xl bg-white/8 motion-reduce:animate-none', height)} key={height} />)}
    </div>
    <div className="grid gap-px overflow-hidden rounded-3xl bg-white/6">
      {[0, 1, 2, 3, 4, 5].map(row => <div className="h-[3.75rem] animate-pulse bg-white/6 motion-reduce:animate-none" key={row} />)}
    </div>
  </div>;
}
