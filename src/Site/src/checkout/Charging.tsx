import { Check, Copy, LoaderCircle } from 'lucide-react';
import type { RefObject } from 'react';
import { button, field, stepTitle } from '../components/ui';
import { cn } from '../lib/cn';
import { demonstration, type Charge, type Method } from './payment';
import { PixCode } from './PixCode';

/**
 * After the way to pay is chosen: the charge while it is made, then the Pix to read or copy, the card partner's page or
 * the boleto. In the demonstration, a button stands in for the bank's confirmation.
 */
export function Charging({ method, charge, email, copied, onCopy, onApprove, onChange, heading, className }: {
  method: Method; charge: Charge | null; email: string; copied: boolean; onCopy: () => void; onApprove: () => void; onChange: () => void;
  heading: RefObject<HTMLHeadingElement | null>; className: string;
}) {
  return (
    <div className={cn('flex flex-col gap-6', className)}>
      {!charge ? (
        <div className="flex min-h-[260px] flex-col items-center justify-center gap-4 text-center" role="status">
          <LoaderCircle aria-hidden="true" className="size-9 text-brand motion-safe:animate-spin" />
          <h1 ref={heading} tabIndex={-1} className="text-xl font-extrabold outline-none">{method === 'pix' ? 'Gerando o Pix…' : method === 'boleto' ? 'Gerando o boleto…' : 'Abrindo o pagamento…'}</h1>
        </div>
      ) : (
        <>
          {method === 'pix' && (
            <div className="flex flex-wrap items-center gap-7 motion-safe:animate-fade">
              <div className="rounded-[20px] p-3 inset-ring inset-ring-line-strong"><PixCode /></div>
              <div className="flex min-w-0 flex-[1_1_280px] flex-col gap-3">
                <h1 ref={heading} tabIndex={-1} className={stepTitle}>Pague com Pix</h1>
                <p className="text-base leading-relaxed text-muted">Abra o app do banco, escolha Pix e leia o QR Code, ou copie o código.</p>
                <div className="flex flex-wrap gap-2">
                  <input readOnly value={charge.pixCode} aria-label="Código Pix" onFocus={event => event.target.select()} className={cn(field, 'h-12 flex-[1_1_200px] font-mono text-sm')} />
                  <button type="button" onClick={onCopy} className={button('outline', 'sm', 'h-12')}>
                    {copied ? <><Check aria-hidden="true" className="size-[18px] text-brand" />Copiado</> : <><Copy aria-hidden="true" className="size-[18px]" />Copiar código</>}
                  </button>
                </div>
                <p className="inline-flex items-center gap-2.5 text-[15px] font-bold">
                  <span className="size-2.5 rounded-full bg-signal-deep motion-safe:animate-pulse-dot" />Aguardando o pagamento · o código vale {charge.minutes} minutos
                </p>
              </div>
            </div>
          )}
          {method === 'card' && (
            <div className="motion-safe:animate-fade">
              <h1 ref={heading} tabIndex={-1} className={stepTitle}>Pagamento com cartão</h1>
              <p className="mt-2 text-base leading-relaxed text-muted">Você termina na página segura do parceiro de pagamentos. A SIPAT Online não guarda os dados do cartão.</p>
            </div>
          )}
          {method === 'boleto' && (
            <div className="motion-safe:animate-fade">
              <h1 ref={heading} tabIndex={-1} className={stepTitle}>Boleto gerado</h1>
              <p className="mt-2 text-base leading-relaxed text-muted">O boleto também vai para <strong className="ph-no-capture text-ink">{email}</strong>. O acesso é criado quando o banco confirmar o pagamento.</p>
            </div>
          )}
          {demonstration && (
            <div className="flex flex-wrap items-center gap-4 rounded-[20px] border-[1.5px] border-dashed border-line-strong p-4">
              <p className="flex-[1_1_240px] text-sm text-muted">Demonstração: na compra de verdade, este passo acontece sozinho quando o banco avisa que o pagamento entrou.</p>
              <button type="button" onClick={onApprove} className={button('dark', 'sm', 'h-12')}>Simular pagamento aprovado</button>
            </div>
          )}
          <button type="button" onClick={onChange} className="self-start rounded-lg text-[15px] font-bold text-brand underline underline-offset-4 hover:text-ink focus-visible:outline-2 focus-visible:outline-offset-4 focus-visible:outline-brand">
            Trocar a forma de pagamento
          </button>
        </>
      )}
    </div>
  );
}
