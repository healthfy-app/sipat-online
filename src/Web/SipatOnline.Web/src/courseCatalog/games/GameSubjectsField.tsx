import { Check, ChevronDown } from 'lucide-react';
import type { VideoSubject } from '@/api';
import { Button } from '@/components/ui/button';
import { cn } from '@/lib/utils';

/** The assuntos the game is filed under: the chosen ones, or all of them to choose from. */
export default function GameSubjectsField({ subjects, chosen, open, onToggle, onOpen }: {
  subjects: VideoSubject[]; chosen: ReadonlySet<string>; open: boolean; onToggle: (id: string) => void; onOpen: () => void;
}) {
  const chosenList = subjects.filter((subject) => chosen.has(subject.id));
  const shownSubjects = open ? subjects : chosenList;

  return (
    <fieldset className="m-0 grid gap-2 border-0 p-0">
      <legend className="mb-2 p-0 text-[0.8125rem] font-semibold">Assuntos</legend>
      <div className="flex flex-wrap items-center gap-2">
        {shownSubjects.map((subject) => (
          <label
            className={cn(
              'flex min-h-8 cursor-pointer items-center gap-1.5 rounded-full border px-3 text-[0.8125rem] font-medium transition-colors motion-safe:animate-arrive',
              'focus-within:ring-2 focus-within:ring-ring',
              chosen.has(subject.id) ? 'border-primary bg-accent text-accent-foreground' : 'border-border text-muted-foreground hover:bg-muted/60',
            )}
            key={subject.id}
          >
            <input checked={chosen.has(subject.id)} className="sr-only" onChange={() => onToggle(subject.id)} type="checkbox" />
            {chosen.has(subject.id) && <Check aria-hidden="true" className="size-3.5" />}
            <span data-no-translate>{subject.name}</span>
          </label>
        ))}
        <Button aria-expanded={open} onClick={onOpen} size="sm" variant="ghost">
          {open ? 'Mostrar só os escolhidos' : chosenList.length === 0 ? 'Escolher assuntos' : 'Trocar assuntos'}
          <ChevronDown className={cn('transition-transform duration-200', open && 'rotate-180')} />
        </Button>
      </div>
    </fieldset>
  );
}
