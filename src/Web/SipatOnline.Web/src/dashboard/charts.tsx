import { useCallback, useRef, useState } from 'react';
import { cn } from '@/lib/utils';

/** A tooltip that follows the hovered or focused mark, inside a relatively positioned container. */
function useHoverTooltip() {
  const containerRef = useRef<HTMLDivElement>(null);
  const [tip, setTip] = useState<{ x: number; y: number; title: string; value: string } | null>(null);

  const show = useCallback((target: Element, title: string, value: string) => {
    const container = containerRef.current;
    if (!container) return;
    const box = container.getBoundingClientRect();
    const mark = target.getBoundingClientRect();
    const x = Math.min(Math.max(mark.left + mark.width / 2 - box.left, 70), Math.max(70, box.width - 70));
    setTip({ x, y: mark.top - box.top, title, value });
  }, []);
  const hide = useCallback(() => setTip(null), []);

  const node = tip ? (
    <div
      className="pointer-events-none absolute z-10 grid -translate-x-1/2 -translate-y-full gap-0.5 whitespace-nowrap rounded-md bg-foreground px-2.5 py-1.5 text-xs text-background shadow-lg"
      role="tooltip"
      style={{ left: tip.x, top: tip.y - 6 }}
    >
      <span className="font-medium opacity-80 first-letter:uppercase">{tip.title}</span>
      <strong className="tabular-nums">{tip.value}</strong>
    </div>
  ) : null;

  return { containerRef, show, hide, node };
}

/** A round top for an axis: 2, 4, then 1/2/2.5/5 × 10ⁿ, kept even so the middle tick is whole. */
export function niceMax(value: number): number {
  if (value <= 2) return 2;
  if (value <= 4) return 4;
  const magnitude = 10 ** Math.floor(Math.log10(value));
  const steps = [1, 2, 2.5, 5, 10].map((step) => step * magnitude);
  const nice = steps.find((step) => step >= value) ?? 10 * magnitude;
  return nice % 2 === 0 ? nice : nice * 2;
}

export interface ColumnPoint { key: string; label: string; longLabel: string; count: number }

/** Thin columns on a recessive grid, one per point, with a tooltip on hover or focus. `onOpen` shows what is in a column. */
export function ColumnChart({ points, color, unit, ariaLabel, height = 'h-40', onOpen }: {
  points: readonly ColumnPoint[]; color: string; unit: (count: number) => string; ariaLabel: string; height?: string; onOpen: (key: string) => void;
}) {
  const tooltip = useHoverTooltip();
  const top = niceMax(Math.max(1, ...points.map((point) => point.count)));
  const ticks = [top, top / 2, 0];
  const labelEvery = Math.ceil(points.length / 7);

  return (
    <div className="relative grid grid-cols-[auto_minmax(0,1fr)] gap-x-2" ref={tooltip.containerRef}>
      <div aria-hidden="true" className={cn('grid content-between text-right text-[0.6875rem] tabular-nums text-muted-foreground', height)}>
        {ticks.map((tick) => <span className="-my-1.5 leading-3" key={tick}>{tick}</span>)}
      </div>
      <div className={cn('relative', height)}>
        <div aria-hidden="true" className="absolute inset-0 grid content-between">
          {ticks.map((tick) => <div className={cn('h-px', tick === 0 ? 'bg-border' : 'bg-border/50')} key={tick} />)}
        </div>
        <div aria-label={ariaLabel} className="absolute inset-0 flex items-end gap-0.5" role="group">
          {points.map((point) => (
            <button
              // an empty column still says what it is, so it is not a disabled button
              aria-disabled={point.count === 0}
              aria-label={`${point.longLabel}: ${unit(point.count)}`}
              className="group m-0 flex h-full min-w-0 flex-1 cursor-pointer items-end justify-center border-0 bg-transparent p-0 outline-none aria-disabled:cursor-default"
              key={point.key}
              onBlur={tooltip.hide}
              onClick={() => { if (point.count > 0) { tooltip.hide(); onOpen(point.key); } }}
              onFocus={(event) => tooltip.show(event.currentTarget, point.longLabel, unit(point.count))}
              onMouseEnter={(event) => tooltip.show(event.currentTarget, point.longLabel, unit(point.count))}
              onMouseLeave={tooltip.hide}
              type="button"
            >
              <span
                className="block w-full max-w-7 rounded-t-[4px] transition-opacity group-hover:opacity-80 group-focus-visible:ring-2 group-focus-visible:ring-ring"
                style={{ backgroundColor: color, height: point.count === 0 ? 0 : `${Math.max(2, (point.count / top) * 100)}%` }}
              />
            </button>
          ))}
        </div>
      </div>
      <span />
      <div aria-hidden="true" className="mt-1.5 flex gap-0.5 text-[0.6875rem] tabular-nums text-muted-foreground">
        {points.map((point, index) => (
          <span className="min-w-0 flex-1 text-center" key={point.key}>{index % labelEvery === 0 ? point.label : ''}</span>
        ))}
      </div>
      {tooltip.node}
    </div>
  );
}
