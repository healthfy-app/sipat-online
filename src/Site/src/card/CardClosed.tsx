import { MessageCircle, QrCode } from 'lucide-react';
import { useState, type RefObject } from 'react';
import { button, errorText, stepTitle } from '../components/ui';
import { whatsapp } from '../lib/contact';

/**
 * No card is taken for this order: the card is off, or the order tried as many as one order may. What is left is the
 * Pix, and the people of SIPAT Online.
 */
export function CardClosed({ message, number, heading, onPix }: {
  message: string; number: string; heading: RefObject<HTMLHeadingElement | null>;
  /** Leaves this page when it works, and throws what the buyer should read when it does not. */
  onPix: () => Promise<void>;
}) {
  const [busy, setBusy] = useState(false);
  const [refusal, setRefusal] = useState<string | null>(null);

  const pix = async () => {
    setBusy(true);
    setRefusal(null);
    try {
      await onPix();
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
        <button type="button" onClick={() => void pix()} disabled={busy} className={button('signal')}>
          <QrCode aria-hidden="true" className="size-[18px]" />{busy ? 'Gerando o Pix…' : 'Pagar com Pix'}
        </button>
        <a href={whatsapp(`Oi, preciso de ajuda para pagar o pedido ${number}.`)} target="_blank" rel="noopener noreferrer" className={button('outline')}>
          <MessageCircle aria-hidden="true" className="size-[18px]" />Falar com a gente
        </a>
      </div>
    </div>
  );
}
