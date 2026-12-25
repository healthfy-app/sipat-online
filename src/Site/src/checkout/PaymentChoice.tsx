import { Info } from 'lucide-react';
import type { RefObject } from 'react';
import { errorText, stepTitle } from '../components/ui';
import { cn } from '../lib/cn';
import { largest, type PlanName } from '../plans';
import { PaymentActions } from './order/PaymentActions';
import { PaymentsUnreachable } from './PaymentsUnreachable';
import { WayOptions } from './WayOptions';
import type { Way } from './ways';
import { promiseOf, texts, titleOf } from './wayTexts';

/**
 * The third step: the payment, by whichever way the platform takes now; with only one there is nothing to choose. Above
 * the largest bracket it asks for a proposal on WhatsApp, and while the platform cannot charge ("off") it closes the sale
 * there too.
 */
export function PaymentChoice({ renewal = false, proposal, off, busy, held = false, onRetry, error, plan, people, ways, way, onWay, onBack, onPay, heading, className }: {
  renewal?: boolean; proposal: boolean; off: boolean; busy: boolean;
  /** The link of a partner has not been read yet: nothing is paid until it is. */
  held?: boolean;
  /** The ways to pay could not be asked: there is nothing to pay with until they are. */
  onRetry?: () => void; error: string | null; plan: PlanName; people: number;
  ways: Way[]; way: Way; onWay: (way: Way) => void;
  onBack: () => void; onPay: () => void; heading: RefObject<HTMLHeadingElement | null>; className: string;
}) {
  // above the largest bracket the sale is by proposal, whatever the server says of the ways to pay
  const unasked = !proposal && onRetry !== undefined;
  const charging = !off && !proposal && !unasked;
  const choosing = charging && ways.length > 1;
  const { icon: Icon, alone, go, going } = texts[way];
  const { lead, next } = promiseOf(way, renewal);
  return (
    <div className={cn('flex flex-col gap-5', className)}>
      <div>
        <h1 ref={heading} tabIndex={-1} className={stepTitle}>{titleOf(off, choosing || unasked, alone)}</h1>
        {!off && !unasked && <p className="mt-1.5 text-base text-muted">{lead}</p>}
      </div>
      {choosing && <WayOptions ways={ways} way={way} onWay={onWay} disabled={busy} />}
      {charging && (
        <div className="flex items-start gap-3.5 rounded-[20px] bg-mint-50 p-4.5">
          <Icon aria-hidden="true" className="size-6 shrink-0 text-brand" />
          <p className="text-[15px] leading-relaxed text-ink-soft">{next}</p>
        </div>
      )}
      {off && !proposal && (
        <p className="flex items-start gap-2.5 rounded-2xl bg-signal-soft p-4 text-sm font-semibold text-signal-ink">
          <Info aria-hidden="true" className="mt-px size-[18px] shrink-0" />O pagamento pelo site não está disponível agora. Fale com a gente no WhatsApp, ou baixe o orçamento em PDF no resumo do pedido.
        </p>
      )}
      {unasked && <PaymentsUnreachable onRetry={onRetry} />}
      {error && <p role="alert" className={errorText}>{error}</p>}
      {held && charging && <p role="status" className="text-sm font-semibold text-muted">O pagamento é liberado assim que o link do parceiro abrir.</p>}
      {proposal && (
        <p className="flex items-start gap-2.5 rounded-2xl bg-signal-soft p-4 text-sm font-semibold text-signal-ink">
          <Info aria-hidden="true" className="mt-px size-[18px] shrink-0" />Acima de {largest} pessoas o preço é sob proposta. Fale com a gente e montamos a da sua empresa.
        </p>
      )}
      <PaymentActions proposal={proposal} off={off} unasked={unasked} plan={plan} people={people} busy={busy} held={held} go={go} going={going} onBack={onBack} onPay={onPay} />
    </div>
  );
}
