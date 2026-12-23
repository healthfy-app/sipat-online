import type { ReactNode } from 'react';
import { Badge } from '@/components/ui/badge';

export default function DashboardPanel({ id, title, count, children }: { id: string; title: string; count: string; children: ReactNode }) {
  return (
    <article aria-labelledby={id} className="grid min-w-0 content-start gap-5 rounded-lg bg-card p-5 shadow-card">
      <div className="flex items-center justify-between gap-3">
        <h2 className="m-0 text-base font-semibold" id={id}>{title}</h2>
        <Badge>{count}</Badge>
      </div>
      {children}
    </article>
  );
}
