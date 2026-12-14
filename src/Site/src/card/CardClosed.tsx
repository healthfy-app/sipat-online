import { MessageCircle } from 'lucide-react';
import { useState, type RefObject } from 'react';
import { button, errorText, stepTitle } from '../components/ui';
import { whatsapp } from '../lib/contact';
import type { Instead } from './instead';

/**
 * No card is taken for this order: the card is off, or the order tried as many as one order may. What is left is the
 * other way to pay it, and the people of SIPAT Online.
 */
export function CardClosed({ message, number, heading, instead }: {
  message: string; number: string; heading: RefObject<HTMLHeadingElement | null>; instead: Instead;
}) {
  const [busy, setBusy] = useState(false);
  const [refusal, setRefusal] = useState<string | null>(null);

  const leave = async () => {
    setBusy(true);
    setRefusal(null);
    try {
      await instead.act();
    } catch (problem) {
      setRefusal(problem instanceof Error && problem.message ? problem.message : 'Não foi possível gerar o Pix agora. Tente de novo em instantes.');
      setBusy(false);
    }
  };

  return (
    <div className="flex flex-col items-start gap-5 motion-safe:animate-fade">
      <div>
        <h1 ref={heading} tabIndex={-1} className={stepTitle}>O cartão não está disponível</h1>
        <p className="mt-1.5 text-base leading-relaxed text-muted">{message}</p>
      </div>
      {refusal && <p role="alert" className={errorText}>{refusal}</p>}
      <div className="flex flex-wrap gap-3">
        <button type="button" onClick={() => void leave()} disabled={busy} className={button('signal')}>
          <instead.icon aria-hidden="true" className="size-[18px]" />{busy ? instead.going : instead.go}
        </button>
        <a href={whatsapp(`Oi, preciso de ajuda para pagar o pedido ${number}.`)} target="_blank" rel="noopener noreferrer" className={button('outline')}>
          <MessageCircle aria-hidden="true" className="size-[18px]" />Falar com a gente
        </a>
      </div>
    </div>
  );
}
