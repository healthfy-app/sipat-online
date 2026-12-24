import { ArrowLeft, ArrowRight, MessageCircle } from 'lucide-react';
import { button } from '../../components/ui';
import { whatsapp } from '../../lib/contact';
import type { PlanName } from '../../plans';

/** Back, and on: the button that pays, or the way to talk to us when the site cannot charge this purchase. */
export function PaymentActions({ proposal, off, unasked, plan, people, busy, held, go, going, onBack, onPay }: {
  proposal: boolean; off: boolean;
  /** The ways to pay could not be asked. */
  unasked: boolean;
  plan: PlanName; people: number; busy: boolean; held: boolean;
  /** What the button that pays says, before and while it does. */
  go: string; going: string;
  onBack: () => void; onPay: () => void;
}) {
  return (
    <div className="flex flex-wrap gap-3">
      <button type="button" onClick={onBack} className={button('outline')}><ArrowLeft aria-hidden="true" className="size-[18px]" />Voltar</button>
      {proposal
        ? <a href={whatsapp(`Oi, somos ${people.toLocaleString('pt-BR')} pessoas e queremos uma proposta do plano ${plan}.`)} target="_blank" rel="noopener noreferrer" className={button('signal')}><MessageCircle aria-hidden="true" className="size-[18px]" />Pedir a proposta</a>
        : off
          ? <a href={whatsapp(`Oi, quero contratar o plano ${plan} para ${people.toLocaleString('pt-BR')} pessoas.`)} target="_blank" rel="noopener noreferrer" className={button('signal')}><MessageCircle aria-hidden="true" className="size-[18px]" />Contratar pelo WhatsApp</a>
          : unasked ? null
          : <button type="button" onClick={onPay} disabled={busy || held} className={button('signal')}>{busy ? going : go} <ArrowRight aria-hidden="true" className="size-[18px]" /></button>}
    </div>
  );
}
