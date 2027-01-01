import { useCallback, useEffect, useRef, useState, type ReactNode } from 'react';
import { SheetFrame } from '@/components/ui/sheet';
import { cn } from '@/lib/utils';
import type { Drill } from './useDrill';
import { SayWhose, type Whose } from './whose';

/** What a step of the way shows. */
export interface DrillView {
  title: string;
  /** The title is somebody's name, and not words of ours. */
  named?: boolean;
  description?: ReactNode;
  body: ReactNode;
}

/** What each kind of step of a page shows, by the name the address gives it, and by what the step is about. */
export type DrillViews = Record<string, (about: string) => DrillView | null>;

/**
 * The panel beside the page, with what the last step of the way shows. A step the page does not have, or that has nothing
 * to show (what it is about is not read yet, or is gone), ends the way there.
 */
export function DrillPanel({ drill, views }: { drill: Drill; views: DrillViews }) {
  const shown: DrillView[] = [];
  for (const { kind, about = '' } of drill.steps) {
    const view = Object.hasOwn(views, kind) ? views[kind](about) : null;
    if (!view) break;
    shown.push(view);
  }
  return shown.length > 0 ? <OpenPanel drill={drill} views={shown} /> : null;
}

function OpenPanel({ drill, views }: { drill: Drill; views: readonly DrillView[] }) {
  // what is on the panel as it opens leaves the focus where the panel puts it
  const [arrived] = useState(views.length);
  const [told, setTold] = useState<ReadonlyMap<string, Whose>>(new Map());
  const say = useCallback((place: string, whose: Whose) => setTold(now => new Map(now).set(place, whose)), []);
  const steps = views.map((view, index) => {
    const { kind, about } = drill.steps[index];
    const place = `${index}.${kind}_${about}`;
    const whose = told.get(place);
    return { ...view, ...(whose && { ...whose, named: true }), place };
  });
  const last = steps.length - 1;
  const { title, named, description } = steps[last];
  const before = steps[last - 1];
  return (
    <SheetFrame back={before && { label: before.title, named: before.named, onBack: drill.back }} className="w-[min(46rem,100vw)]"
      description={description} named={named} onClose={drill.close} title={title}>
      <div className="relative min-h-0 flex-1">
        {steps.map(({ place, ...view }, index) => <Layer arrived={index < arrived} current={index === last} key={place} onSay={say} place={place} view={view} />)}
      </div>
    </SheetFrame>
  );
}

/**
 * One step on the panel. The ones before the last stay under it as they were left, with what was typed and how far they
 * were scrolled, so going back finds the same line of the same list, with the focus on it.
 */
function Layer({ view, place, current, arrived, onSay }: {
  view: DrillView; place: string; current: boolean; arrived: boolean; onSay: (place: string, whose: Whose) => void;
}) {
  const say = useCallback((whose: Whose) => onSay(place, whose), [onSay, place]);
  const layer = useRef<HTMLDivElement>(null);
  const used = useRef<HTMLElement | null>(null);
  const seen = useRef(arrived);
  useEffect(() => {
    if (current && !seen.current) (used.current?.isConnected ? used.current : layer.current)?.focus({ preventScroll: true });
    seen.current = current;
  }, [current]);
  return (
    <div
      aria-hidden={!current || undefined}
      aria-label={view.title}
      className={cn('absolute inset-0 overflow-y-auto px-5 py-5 outline-none', !current && 'invisible')}
      data-no-translate={view.named ? 'hints' : undefined}
      inert={!current}
      onFocus={event => { if (event.target !== event.currentTarget) used.current = event.target; }}
      ref={layer}
      role="group"
      tabIndex={-1}
    >
      <SayWhose value={say}>{view.body}</SayWhose>
    </div>
  );
}
