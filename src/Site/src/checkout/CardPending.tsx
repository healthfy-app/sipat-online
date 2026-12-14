import { CreditCard, MessageCircle, QrCode, ReceiptText } from 'lucide-react';
import type { RefObject } from 'react';
import { button } from '../components/ui';
import { whatsapp } from '../lib/contact';
import { Answer, type Said } from './Answer';
import { Title } from './Title';
import type { Way } from './ways';

/**
 * An order whose buyer chose the card and has not paid: the way to the card's own page, and the other ways instead. Where
 * the platform takes no card any more, only those are left.
 */
export function CardPending({ ways, busy, said, heading, onWay }: {
  ways: Way[]; busy: Way | null; said: Said | null; heading?: RefObject<HTMLHeadingElement | null>; onWay: (way: Way) => void;
}) {
  const card = ways.includes('card');
  const pix = ways.includes('pix');
  return (
    <div className="flex flex-col items-start gap-5 motion-safe:animate-fade">
      <div>
        <Title heading={heading}>Falta o pagamento</Title>
        <p className="mt-1.5 text-base leading-relaxed text-muted">
          {card
            ? 'O pedido está feito. Para pagar com cartão, você digita os dados em uma página separada, que fala direto com o PicPay.'
            : ways.length > 0 ? `O pedido está feito. O pagamento com cartão não está disponível agora: pague ${pix ? 'com Pix' : 'por boleto'}.`
              : 'O pedido está feito, mas o pagamento pelo site não está disponível agora. Fale com a gente no WhatsApp.'}
        </p>
      </div>
      <Answer said={said} />
      <div className="flex flex-wrap gap-3">
        {card && <button type="button" onClick={() => onWay('card')} className={button('signal')}><CreditCard aria-hidden="true" className="size-[18px]" />Pagar com cartão</button>}
        {pix && (
          <button type="button" onClick={() => onWay('pix')} disabled={busy !== null} className={button(card ? 'outline' : 'signal')}>
            <QrCode aria-hidden="true" className="size-[18px]" />{busy === 'pix' ? 'Gerando o Pix…' : 'Pagar com Pix'}
          </button>
        )}
        {ways.includes('boleto') && (
          <button type="button" onClick={() => onWay('boleto')} disabled={busy !== null} className={button(card || pix ? 'outline' : 'signal')}>
            <ReceiptText aria-hidden="true" className="size-[18px]" />{busy === 'boleto' ? 'Gerando o boleto…' : 'Gerar um boleto'}
          </button>
        )}
        {ways.length === 0 && (
          <a href={whatsapp('Oi, fiz um pedido no site e quero pagar.')} target="_blank" rel="noopener noreferrer" className={button('signal')}><MessageCircle aria-hidden="true" className="size-[18px]" />Falar com a gente</a>
        )}
      </div>
    </div>
  );
}
