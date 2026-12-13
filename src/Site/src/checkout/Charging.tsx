import { Check, Copy } from 'lucide-react';
import { useState, type RefObject } from 'react';
import { button, errorText, stepTitle } from '../components/ui';
import type { Order } from './payment';
import { PixCode } from './PixCode';

/**
 * An order waiting for its payment: the Pix to read or copy. The page itself notices when the payment enters; "Já paguei"
 * asks right away. Where the platform takes a card too, the way to the card's page is here.
 */
export function Charging({ order, busy, error, onCheck, onRenew, onCard, heading }: {
  order: Order; busy: boolean; error: string | null; onCheck: () => void; onRenew: () => void; onCard?: () => void; heading: RefObject<HTMLHeadingElement | null>;
}) {
  const link = 'min-h-11 rounded-lg font-bold text-brand underline underline-offset-4 hover:text-ink focus-visible:outline-2 focus-visible:outline-offset-4 focus-visible:outline-brand disabled:opacity-60';
  const [copied, setCopied] = useState(false);
  const copy = () => navigator.clipboard?.writeText(order.pixCode ?? '').then(() => setCopied(true), () => setCopied(false));

  return (
    <div className="flex flex-col gap-6 motion-safe:animate-fade">
      <div className="flex flex-wrap items-center gap-7">
        {order.pixCode && <div className="rounded-[20px] bg-white p-3 inset-ring inset-ring-line-strong"><PixCode code={order.pixCode} /></div>}
        <div className="flex min-w-0 flex-[1_1_280px] flex-col gap-3">
          <h1 ref={heading} tabIndex={-1} className={stepTitle}>Pague com Pix</h1>
          <p className="text-base leading-relaxed text-muted">Abra o app do banco, escolha Pix e leia o QR Code, ou copie o código.</p>
          <div className="flex flex-wrap gap-2">
            {/* the field's look at the height of the button beside it; `cn` only joins, so the list is written whole */}
            <input readOnly value={order.pixCode ?? ''} aria-label="Código Pix" onFocus={event => event.target.select()}
              className="h-12 min-w-0 flex-[1_1_200px] rounded-[14px] border-[1.5px] border-line-strong bg-surface px-3.5 font-mono text-sm font-semibold text-ink outline-none transition-[border-color,box-shadow] duration-150 focus:border-brand focus:ring-4 focus:ring-brand/15" />
            <button type="button" onClick={() => void copy()} className={button('outline', 'sm', 'h-12')}>
              {copied ? <><Check aria-hidden="true" className="size-[18px] text-brand" />Copiado</> : <><Copy aria-hidden="true" className="size-[18px]" />Copiar código</>}
            </button>
          </div>
        </div>
      </div>

      <div className="flex flex-wrap items-center gap-x-5 gap-y-3 rounded-[20px] bg-canvas p-4">
        <p className="inline-flex flex-[1_1_220px] items-center gap-2.5 text-[15px] font-bold" role="status">
          <span className="size-2.5 rounded-full bg-signal-deep motion-safe:animate-pulse-dot" />Aguardando o pagamento
        </p>
        <button type="button" onClick={onCheck} disabled={busy} className={button('outline', 'sm')}>Já paguei</button>
      </div>
      {error && <p role="alert" className={errorText}>{error}</p>}

      <div className="flex flex-col text-[15px]">
        <div className="flex flex-wrap items-center gap-x-4">
          <span className="text-muted">O código vale por 1 hora. O seu venceu?</span>
          <button type="button" disabled={busy} onClick={onRenew} className={link}>Gerar um novo código</button>
        </div>
        {onCard && (
          <div className="flex flex-wrap items-center gap-x-4">
            <span className="text-muted">Prefere o cartão de crédito?</span>
            <button type="button" disabled={busy} onClick={onCard} className={link}>Pagar com cartão</button>
          </div>
        )}
      </div>
    </div>
  );
}
