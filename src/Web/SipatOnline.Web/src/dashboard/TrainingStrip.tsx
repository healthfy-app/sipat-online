import { DrillText } from '@/drill/DrillNumber';
import DrawBanner from '../draws/DrawBanner';
import type { useDrawMoment } from '../draws/useDrawMoment';
import type { StripPart } from './stripOf';

/** The line under the training chosen, with the draw's mark at its end. */
export default function TrainingStrip({ parts, unitFirst, draw, onOpen }: {
  parts: readonly StripPart[]; unitFirst: boolean; draw: ReturnType<typeof useDrawMoment>['moment']; onOpen: (key: string) => void;
}) {
  return (
    <p className="m-0 flex min-h-9 flex-wrap items-center gap-x-2 gap-y-1 text-sm text-muted-foreground">
      {parts.map(({ text, opens }, index) => <span className="inline-flex items-center gap-2" key={text}>
        {index > 0 && <span aria-hidden="true">·</span>}
        {index === 0 && unitFirst ? <span className="font-semibold text-foreground" data-no-translate>{text}</span>
          : opens ? <DrillText onOpen={() => onOpen(opens)}>{text}</DrillText> : <span>{text}</span>}
      </span>)}
      {(draw?.kind === 'soon' || draw?.kind === 'published') && <><span aria-hidden="true">·</span><DrawBanner moment={draw} part="note" /></>}
    </p>
  );
}
