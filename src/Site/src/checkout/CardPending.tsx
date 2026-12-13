import { CreditCard, QrCode } from 'lucide-react';
import type { RefObject } from 'react';
import { button, errorText, stepTitle } from '../components/ui';
import type { CardTerms } from './payment';

/**
 * An order whose buyer chose the card and has not paid: the way to the card's own page, and the Pix instead. Where the
 * platform takes no card any more, only the Pix is left.
 */
export function CardPending({ card, busy, error, heading, onCard, onPix }: {
  card: CardTerms | null; busy: boolean; error: string | null; heading: RefObject<HTMLHeadingElement | null>; onCard: () => void; onPix: () => void;
}) {
  return (
    <div className="flex flex-col items-start gap-5 motion-safe:animate-fade">
      <div>
        <h1 ref={heading} tabIndex={-1} className={stepTitle}>Falta o pagamento</h1>
        <p className="mt-1.5 text-base leading-relaxed text-muted">
          {card
            ? 'O pedido está feito. Para pagar com cartão, você digita os dados em uma página separada, que fala direto com o PicPay.'
            : 'O pedido está feito. O pagamento com cartão não está disponível agora: pague com Pix.'}
        </p>
      </div>
      {error && <p role="alert" className={errorText}>{error}</p>}
      <div className="flex flex-wrap gap-3">
        {card && <button type="button" onClick={onCard} className={button('signal')}><CreditCard aria-hidden="true" className="size-[18px]" />Pagar com cartão</button>}
        <button type="button" onClick={onPix} disabled={busy} className={button(card ? 'outline' : 'signal')}>
          <QrCode aria-hidden="true" className="size-[18px]" />{busy ? 'Gerando o Pix…' : 'Pagar com Pix'}
        </button>
      </div>
    </div>
  );
}
