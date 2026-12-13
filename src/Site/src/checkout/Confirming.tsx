import { LoaderCircle } from 'lucide-react';
import type { RefObject } from 'react';
import { stepTitle } from '../components/ui';

/**
 * A card was sent and the bank's answer has not come back. The page that shows this asks again by itself, and nothing
 * else pays the order in the meantime: there is nothing to press.
 */
export function Confirming({ heading }: { heading: RefObject<HTMLHeadingElement | null> }) {
  return (
    <div role="status" className="flex min-h-[260px] flex-col items-center justify-center gap-4 text-center motion-safe:animate-fade">
      <LoaderCircle aria-hidden="true" className="size-9 text-brand motion-safe:animate-spin" />
      <h1 ref={heading} tabIndex={-1} className={stepTitle}>Confirmando o pagamento…</h1>
      <p className="max-w-[46ch] text-base leading-relaxed text-muted">
        O cartão foi enviado e a resposta do banco ainda não chegou. Pode levar até 2 minutos, e esta página avisa sozinha. Não envie o cartão de novo.
      </p>
    </div>
  );
}
