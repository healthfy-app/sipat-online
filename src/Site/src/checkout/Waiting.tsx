import type { ReactNode } from 'react';
import { button } from '../components/ui';

/**
 * What the order waits for, with a light that beats while the page looks by itself, and the button that asks now. What
 * the answer was is said by whoever asked.
 */
export function Waiting({ children, ask, busy = false, onAsk }: { children: ReactNode; ask?: string; busy?: boolean; onAsk?: () => void }) {
  return (
    <div className="flex flex-wrap items-center gap-x-5 gap-y-3 rounded-[20px] bg-canvas p-4">
      <p className="inline-flex flex-[1_1_220px] items-center gap-2.5 text-[15px] font-bold" role="status">
        <span className="size-2.5 shrink-0 rounded-full bg-signal-deep motion-safe:animate-pulse-dot" />{children}
      </p>
      {ask && <button type="button" onClick={onAsk} disabled={busy} className={button('outline', 'sm')}>{ask}</button>}
    </div>
  );
}
