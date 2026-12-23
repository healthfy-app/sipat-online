import { ArrowRight, LoaderCircle } from 'lucide-react';
import type { RefObject } from 'react';
import { Link } from 'react-router-dom';
import { button, stepTitle } from '../components/ui';
import type { RenewalState } from './RenewalCheckout';

/** What the checkout shows of a renewal before it opens: the wait, or why it did not. */
export function RenewalOpening({ renewal, onRetry, heading }: { renewal: RenewalState; onRetry: () => void; heading: RefObject<HTMLHeadingElement | null> }) {
  if (renewal?.state === 'loading') {
    return (
      <div role="status" className="flex min-h-[260px] flex-col items-center justify-center gap-4 text-center">
        <LoaderCircle aria-hidden="true" className="size-9 text-brand motion-safe:animate-spin" />
        <p className="text-xl font-extrabold">Abrindo a renovação…</p>
      </div>
    );
  }
  if (renewal?.state !== 'refused') return null;
  return (
    <div className="flex flex-col items-start gap-5">
      <div>
        <h1 ref={heading} tabIndex={-1} className={stepTitle}>Não foi possível abrir a renovação</h1>
        <p role="alert" className="mt-1.5 text-base leading-relaxed text-muted">{renewal.message}</p>
      </div>
      <div className="flex flex-wrap gap-3">
        {renewal.retry && <button type="button" onClick={onRetry} className={button('signal')}>Tentar de novo</button>}
        <Link to="/contratar" className={button('outline')}>Contratar uma nova SIPAT <ArrowRight aria-hidden="true" className="size-[18px]" /></Link>
      </div>
    </div>
  );
}
