import { Check, Copy, ExternalLink } from 'lucide-react';
import { useState, type RefObject } from 'react';
import { button, errorText, field, stepTitle } from '../components/ui';
import { cn } from '../lib/cn';
import { methods } from './methods';
import type { Method, Order } from './payment';
import { PixCode } from './PixCode';

/**
 * An order waiting for its payment: the Pix to read or copy, the gateway's page for the card (its number never passes
 * through here) or the boleto. The page itself notices when the payment enters; "Já paguei" asks right away.
 */
export function Charging({ order, busy, error, onCheck, onMethod, heading }: {
  order: Order; busy: boolean; error: string | null; onCheck: () => void; onMethod: (method: Method) => void; heading: RefObject<HTMLHeadingElement | null>;
}) {
  const [copied, setCopied] = useState(false);
  const method = order.method.toLowerCase() as Method;
  const copy = () => navigator.clipboard?.writeText(order.pixCode ?? '').then(() => setCopied(true), () => setCopied(false));

  return (
    <div className="flex flex-col gap-6 motion-safe:animate-fade">
      {method === 'pix' && (
        <div className="flex flex-wrap items-center gap-7">
          {order.pixCode && <div className="rounded-[20px] bg-white p-3 inset-ring inset-ring-line-strong"><PixCode code={order.pixCode} /></div>}
          <div className="flex min-w-0 flex-[1_1_280px] flex-col gap-3">
            <h1 ref={heading} tabIndex={-1} className={stepTitle}>Pague com Pix</h1>
            <p className="text-base leading-relaxed text-muted">Abra o app do banco, escolha Pix e leia o QR Code, ou copie o código.</p>
            <div className="flex flex-wrap gap-2">
              <input readOnly value={order.pixCode ?? ''} aria-label="Código Pix" onFocus={event => event.target.select()} className={cn(field, 'ph-no-capture h-12 flex-[1_1_200px] font-mono text-sm')} />
              <button type="button" onClick={() => void copy()} className={button('outline', 'sm', 'h-12')}>
                {copied ? <><Check aria-hidden="true" className="size-[18px] text-brand" />Copiado</> : <><Copy aria-hidden="true" className="size-[18px]" />Copiar código</>}
              </button>
            </div>
          </div>
        </div>
      )}
      {method === 'card' && (
        <div className="flex flex-col items-start gap-4">
          <div>
            <h1 ref={heading} tabIndex={-1} className={stepTitle}>Pagamento com cartão</h1>
            <p className="mt-2 text-base leading-relaxed text-muted">Você digita o cartão na página segura do Asaas, nosso parceiro de pagamentos, que abre em outra aba. A SIPAT Online não recebe os dados do cartão. Depois de pagar, volte para esta página.</p>
          </div>
          {order.pageUrl && <a href={order.pageUrl} target="_blank" rel="noopener noreferrer" className={button('signal')}>Pagar com cartão <ExternalLink aria-hidden="true" className="size-[18px]" /></a>}
        </div>
      )}
      {method === 'boleto' && (
        <div className="flex flex-col items-start gap-4">
          <div>
            <h1 ref={heading} tabIndex={-1} className={stepTitle}>Boleto gerado</h1>
            <p className="mt-2 text-base leading-relaxed text-muted">Quando o banco confirmar o pagamento (em geral, no dia útil seguinte), o link para criar o acesso chega em <strong className="ph-no-capture break-all text-ink">{order.email}</strong>. Pode fechar esta página.</p>
          </div>
          {(order.boletoUrl ?? order.pageUrl) && <a href={order.boletoUrl ?? order.pageUrl ?? undefined} target="_blank" rel="noopener noreferrer" className={button('signal')}>Abrir o boleto <ExternalLink aria-hidden="true" className="size-[18px]" /></a>}
        </div>
      )}

      <div className="flex flex-wrap items-center gap-x-5 gap-y-3 rounded-[20px] bg-canvas p-4">
        <p className="inline-flex flex-[1_1_220px] items-center gap-2.5 text-[15px] font-bold" role="status">
          <span className="size-2.5 rounded-full bg-signal-deep motion-safe:animate-pulse-dot" />Aguardando o pagamento
        </p>
        <button type="button" onClick={onCheck} disabled={busy} className={button('outline', 'sm')}>Já paguei</button>
      </div>
      {error && <p role="alert" className={errorText}>{error}</p>}

      <div className="flex flex-wrap items-center gap-x-4 gap-y-2 text-[15px]">
        <span className="text-muted">Prefere outra forma?</span>
        {methods.filter(item => item.id !== method).map(item => (
          <button key={item.id} type="button" disabled={busy} onClick={() => onMethod(item.id)}
            className="min-h-11 rounded-lg font-bold text-brand underline underline-offset-4 hover:text-ink focus-visible:outline-2 focus-visible:outline-offset-4 focus-visible:outline-brand disabled:opacity-60">
            {item.label}
          </button>
        ))}
      </div>
    </div>
  );
}
