import DrawBanner from '../draws/DrawBanner';
import type { useDrawMoment } from '../draws/useDrawMoment';

/** The line under the training chosen, with the draw's mark at its end. */
export default function TrainingStrip({ parts, unitFirst, draw }: { parts: string[]; unitFirst: boolean; draw: ReturnType<typeof useDrawMoment>['moment'] }) {
  return (
    <p className="m-0 flex min-h-9 flex-wrap items-center gap-x-2 gap-y-1 text-sm text-muted-foreground">
      {parts.map((part, index) => <span className="inline-flex items-center gap-2" key={part}>
        {index > 0 && <span aria-hidden="true">·</span>}
        {index === 0 && unitFirst ? <span className="font-semibold text-foreground" data-no-translate>{part}</span> : <span>{part}</span>}
      </span>)}
      {(draw?.kind === 'soon' || draw?.kind === 'published') && <><span aria-hidden="true">·</span><DrawBanner moment={draw} part="note" /></>}
    </p>
  );
}
