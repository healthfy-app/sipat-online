import { ArrowLeft, ArrowRight, Info, MessageCircle, QrCode } from 'lucide-react';
import type { RefObject } from 'react';
import { button, errorText, stepTitle } from '../components/ui';
import { cn } from '../lib/cn';
import { whatsapp } from '../lib/contact';
import { largest, type PlanName } from '../plans';

/**
 * The third step: the payment, by Pix. Above the largest bracket it asks for a proposal on WhatsApp, and while the platform cannot
 * charge ("off") it closes the sale there too.
 */
export function PaymentChoice({ proposal, off, busy, error, plan, people, onBack, onPay, heading, className }: {
  proposal: boolean; off: boolean; busy: boolean; error: string | null; plan: PlanName; people: number;
  onBack: () => void; onPay: () => void; heading: RefObject<HTMLHeadingElement | null>; className: string;
}) {
  return (
    <div className={cn('flex flex-col gap-5', className)}>
      <div>
        <h1 ref={heading} tabIndex={-1} className={stepTitle}>{off ? 'Feche a compra com a gente' : 'Pague com Pix'}</h1>
        {!off && <p className="mt-1.5 text-base text-muted">Assim que o pagamento for aprovado, você cria a senha e o portal entra no ar.</p>}
      </div>
      {!off && !proposal && (
        <div className="flex items-start gap-3.5 rounded-[20px] bg-mint-50 p-4.5">
          <QrCode aria-hidden="true" className="size-6 shrink-0 text-brand" />
          <p className="text-[15px] leading-relaxed text-ink-soft">No próximo passo aparece o QR Code, para ler com o app do banco, e o código para copiar e colar. A confirmação costuma sair em segundos.</p>
        </div>
      )}
      {off && !proposal && (
        <p className="flex items-start gap-2.5 rounded-2xl bg-signal-soft p-4 text-sm font-semibold text-signal-ink">
          <Info aria-hidden="true" className="mt-px size-[18px] shrink-0" />O pagamento pelo site não está disponível agora. Fale com a gente no WhatsApp, ou baixe o orçamento em PDF no resumo do pedido.
        </p>
      )}
      {error && <p role="alert" className={errorText}>{error}</p>}
      {proposal && (
        <p className="flex items-start gap-2.5 rounded-2xl bg-signal-soft p-4 text-sm font-semibold text-signal-ink">
          <Info aria-hidden="true" className="mt-px size-[18px] shrink-0" />Acima de {largest} pessoas o preço é sob proposta. Fale com a gente e montamos a da sua empresa.
        </p>
      )}
      <div className="flex flex-wrap gap-3">
        <button type="button" onClick={onBack} className={button('outline')}><ArrowLeft aria-hidden="true" className="size-[18px]" />Voltar</button>
        {proposal
          ? <a href={whatsapp(`Oi, somos ${people.toLocaleString('pt-BR')} pessoas e queremos uma proposta do plano ${plan}.`)} target="_blank" rel="noopener noreferrer" className={button('signal')}><MessageCircle aria-hidden="true" className="size-[18px]" />Pedir a proposta</a>
          : off
            ? <a href={whatsapp(`Oi, quero contratar o plano ${plan} para ${people.toLocaleString('pt-BR')} pessoas.`)} target="_blank" rel="noopener noreferrer" className={button('signal')}><MessageCircle aria-hidden="true" className="size-[18px]" />Contratar pelo WhatsApp</a>
            : <button type="button" onClick={onPay} disabled={busy} className={button('signal')}>{busy ? 'Gerando o Pix…' : 'Gerar o Pix'} <ArrowRight aria-hidden="true" className="size-[18px]" /></button>}
      </div>
    </div>
  );
}
