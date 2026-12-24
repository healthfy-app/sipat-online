import type { ReactNode } from 'react';
import { Users } from 'lucide-react';

/**
 * The training the follow-up screen is about, and who it is for. With one training only there is nothing to pick: it is
 * said, with who it is for. `audience`: absent when it is not known, or the company has no units to tell apart.
 */
export function TrainingSelect({ trainings, value, onChange, audience, children }: {
  trainings: readonly { id: string; title: string }[]; value: string | null; onChange: (id: string | null) => void; audience?: ReactNode;
  /** More about the training on screen, in the same line. */
  children?: ReactNode;
}) {
  const only = trainings.length === 1 ? trainings[0] : null;
  const picks = trainings.length > 1 || !!(only && audience);
  if (!picks && !children) return null;
  const forWhom = audience && <p className="m-0 flex min-h-9 items-center gap-1.5 text-sm">
    <Users aria-hidden="true" className="size-4 shrink-0 text-muted-foreground" />
    <span className="text-muted-foreground">Para quem:</span>
    <strong className="font-semibold">{audience}</strong>
  </p>;
  return <div className="flex flex-wrap items-end gap-x-4 gap-y-2">
    {!picks ? null : only
      ? <p className="m-0 flex min-h-9 items-center text-sm font-semibold" data-no-translate>{only.title}</p>
      : <label className="grid min-w-0 gap-1 text-sm font-medium">
        Treinamento
        <select className="h-9 min-w-0 max-w-full rounded-md border border-input bg-background px-2 text-sm sm:w-72"
          onChange={event => onChange(event.target.value || null)} value={value ?? ''}>
          <option value="">Todos os treinamentos</option>
          {trainings.map(item => <option data-no-translate key={item.id} value={item.id}>{item.title}</option>)}
        </select>
      </label>}
    {picks && forWhom}
    {children}
  </div>;
}
