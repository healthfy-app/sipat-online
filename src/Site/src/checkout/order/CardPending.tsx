import { CreditCard, ExternalLink, MessageCircle, QrCode, ReceiptText } from 'lucide-react';
import type { RefObject } from 'react';
import { button } from '../../components/ui';
import { whatsapp } from '../../lib/contact';
import { Answer, type Said } from '../Answer';
import { OtherWays } from '../OtherWays';
import type { Order } from '../payment';
import { Title } from '../Title';
import { Waiting } from '../Waiting';
import type { Way } from '../ways';

/**
 * An order to be paid by card: the way to the gateway's page, which takes the card in another tab, while this one waits
 * and moves on by itself. Without that page, what is left is to ask for one or to pay another way.
 */
export function CardPending({ order, ways, busy, said, heading, onCheck, onWay }: {
  order: Order; ways: Way[]; busy: Way | 'check' | null; said: Said | null; heading?: RefObject<HTMLHeadingElement | null>;
  onCheck: () => void; onWay: (way: Way) => void;
}) {
  if (!order.pageUrl) return <NoPage ways={ways} busy={busy} said={said} heading={heading} onWay={onWay} />;
  const others = ways.filter(way => way !== 'card');
  return (
    <div className="flex flex-col gap-6 motion-safe:animate-fade">
      <div>
        <Title heading={heading}>Pague com o cartão</Title>
        <p className="mt-1.5 text-base leading-relaxed text-muted">
          O cartão é digitado na página do Asaas, que processa o pagamento. Ela abre em outra aba: quando pagar, volte para esta, que continua sozinha.
        </p>
      </div>
      <a href={order.pageUrl} target="_blank" rel="noopener noreferrer" className={button('signal', 'md', 'self-start')}>
        <CreditCard aria-hidden="true" className="size-[18px]" />Pagar com cartão<ExternalLink aria-hidden="true" className="size-4" /><span className="sr-only">(abre em outra aba)</span>
      </a>
      <Waiting ask="Já paguei" busy={busy !== null} onAsk={onCheck}>Aguardando o pagamento</Waiting>
      <Answer said={said} />
      {others.length > 0 && <div className="flex flex-col text-[15px]"><OtherWays ways={others} busy={busy !== null} onWay={onWay} /></div>}
    </div>
  );
}

function NoPage({ ways, busy, said, heading, onWay }: {
  ways: Way[]; busy: Way | 'check' | null; said: Said | null; heading?: RefObject<HTMLHeadingElement | null>; onWay: (way: Way) => void;
}) {
  const card = ways.includes('card');
  const pix = ways.includes('pix');
  return (
    <div className="flex flex-col items-start gap-5 motion-safe:animate-fade">
      <div>
        <Title heading={heading}>Falta o pagamento</Title>
        <p className="mt-1.5 text-base leading-relaxed text-muted">
          {card ? 'O pedido está feito. Escolha como pagar.'
            : ways.length > 0 ? `O pedido está feito. O pagamento com cartão não está disponível agora: pague ${pix ? 'com Pix' : 'por boleto'}.`
              : 'O pedido está feito, mas o pagamento pelo site não está disponível agora. Fale com a gente no WhatsApp.'}
        </p>
      </div>
      <Answer said={said} />
      <div className="flex flex-wrap gap-3">
        {card && (
          <button type="button" onClick={() => onWay('card')} disabled={busy !== null} className={button('signal')}>
            <CreditCard aria-hidden="true" className="size-[18px]" />{busy === 'card' ? 'Preparando…' : 'Pagar com cartão'}
          </button>
        )}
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
