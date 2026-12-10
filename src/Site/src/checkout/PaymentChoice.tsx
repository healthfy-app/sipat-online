import { ArrowLeft, ArrowRight, CreditCard, FileText, Info, MessageCircle, QrCode } from 'lucide-react';
import type { RefObject } from 'react';
import { button, stepTitle } from '../components/ui';
import { cn } from '../lib/cn';
import { whatsapp } from '../lib/contact';
import { mark } from '../lib/funnel';
import { largest, type PlanName } from '../plans';
import type { Method } from './payment';

const methods: { id: Method; label: string; note: string; action: string; icon: typeof QrCode }[] = [
  { id: 'pix', label: 'Pix', note: 'Aprovado na hora', action: 'Pagar com Pix', icon: QrCode },
  { id: 'card', label: 'Cartão de crédito', note: 'Aprovado na hora, à vista ou parcelado', action: 'Ir para o pagamento', icon: CreditCard },
  { id: 'boleto', label: 'Boleto', note: 'Libera quando o banco confirmar', action: 'Gerar boleto', icon: FileText },
];

/** The third step: the way to pay or, above the largest bracket, the request for a proposal on WhatsApp. */
export function PaymentChoice({ method, onMethod, proposal, plan, people, onBack, onPay, heading, className }: {
  method: Method; onMethod: (method: Method) => void; proposal: boolean; plan: PlanName; people: number;
  onBack: () => void; onPay: () => void; heading: RefObject<HTMLHeadingElement | null>; className: string;
}) {
  const chosen = methods.find(item => item.id === method)!;
  return (
    <div className={cn('flex flex-col gap-5', className)}>
      <div>
        <h1 ref={heading} tabIndex={-1} className={stepTitle}>Como prefere pagar?</h1>
        <p className="mt-1.5 text-base text-muted">O acesso é criado assim que o pagamento for aprovado.</p>
      </div>
      <div role="radiogroup" aria-label="Forma de pagamento" className="grid gap-3 sm:grid-cols-3">
        {methods.map(item => (
          <button key={item.id} type="button" role="radio" aria-checked={item.id === method} onClick={() => onMethod(item.id)}
            className="flex flex-col gap-2 rounded-[20px] bg-surface p-4.5 text-left inset-ring inset-ring-line-strong transition-[scale,background-color,box-shadow] duration-200 hover:bg-canvas active:scale-[0.98] aria-checked:bg-mint-50 aria-checked:inset-ring-2 aria-checked:inset-ring-brand focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-brand">
            <item.icon aria-hidden="true" className="size-6 text-brand" />
            <span className="text-[17px] font-extrabold">{item.label}</span>
            <span className="text-sm leading-snug text-muted">{item.note}</span>
          </button>
        ))}
      </div>
      {proposal && (
        <p className="flex items-start gap-2.5 rounded-2xl bg-signal-soft p-4 text-sm font-semibold text-signal-ink">
          <Info aria-hidden="true" className="mt-px size-[18px] shrink-0" />Acima de {largest} pessoas o preço é sob proposta. Fale com a gente e montamos a da sua empresa.
        </p>
      )}
      <div className="flex flex-wrap gap-3">
        <button type="button" onClick={onBack} className={button('outline')}><ArrowLeft aria-hidden="true" className="size-[18px]" />Voltar</button>
        {proposal
          ? <a href={whatsapp(`Oi, somos ${people.toLocaleString('pt-BR')} pessoas e queremos uma proposta do plano ${plan}.`)} target="_blank" rel="noopener noreferrer" onClick={() => mark('pediu_a_proposta', { plano: plan, pessoas: people })} className={button('signal')}><MessageCircle aria-hidden="true" className="size-[18px]" />Pedir a proposta</a>
          : <button type="button" onClick={onPay} className={button('signal')}>{chosen.action} <ArrowRight aria-hidden="true" className="size-[18px]" /></button>}
      </div>
    </div>
  );
}
