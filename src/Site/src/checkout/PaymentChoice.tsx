import { ArrowLeft, ArrowRight, CreditCard, Info, MessageCircle, QrCode, type LucideIcon } from 'lucide-react';
import type { RefObject } from 'react';
import { button, errorText, stepTitle } from '../components/ui';
import { cn } from '../lib/cn';
import { whatsapp } from '../lib/contact';
import { largest, type PlanName } from '../plans';
import type { CardTerms } from './payment';

/** How the buyer pays: the Pix, or a card typed on its own page. */
export type Way = 'pix' | 'card';

/**
 * The third step: the payment. By Pix; and where the platform takes a card typed on the site, by whichever of the two
 * the buyer chooses. Above the largest bracket it asks for a proposal on WhatsApp, and while the platform cannot charge
 * ("off") it closes the sale there too.
 */
export function PaymentChoice({ proposal, off, busy, error, plan, people, card, way, onWay, onBack, onPay, heading, className }: {
  proposal: boolean; off: boolean; busy: boolean; error: string | null; plan: PlanName; people: number;
  /** The terms of the card, when the buyer may choose it. */
  card: CardTerms | null; way: Way; onWay: (way: Way) => void;
  onBack: () => void; onPay: () => void; heading: RefObject<HTMLHeadingElement | null>; className: string;
}) {
  const charging = !off && !proposal;
  const choosing = charging && card !== null;
  const byCard = choosing && way === 'card';
  return (
    <div className={cn('flex flex-col gap-5', className)}>
      <div>
        <h1 ref={heading} tabIndex={-1} className={stepTitle}>{off ? 'Feche a compra com a gente' : choosing ? 'Como você quer pagar?' : 'Pague com Pix'}</h1>
        {!off && <p className="mt-1.5 text-base text-muted">Assim que o pagamento for aprovado, você cria a senha e o portal entra no ar.</p>}
      </div>
      {choosing && (
        <fieldset disabled={busy} className="grid min-w-0 gap-3 sm:grid-cols-2">
          <legend className="sr-only">Forma de pagamento</legend>
          <Option icon={QrCode} title="Pix" detail="Aprovado em segundos" checked={!byCard} onChoose={() => onWay('pix')} />
          <Option icon={CreditCard} title="Cartão de crédito" detail={card.installments > 1 ? `Em até ${card.installments}x sem juros` : 'À vista, no crédito'} checked={byCard} onChoose={() => onWay('card')} />
        </fieldset>
      )}
      {charging && (
        <div className="flex items-start gap-3.5 rounded-[20px] bg-mint-50 p-4.5">
          {byCard ? <CreditCard aria-hidden="true" className="size-6 shrink-0 text-brand" /> : <QrCode aria-hidden="true" className="size-6 shrink-0 text-brand" />}
          <p className="text-[15px] leading-relaxed text-ink-soft">
            {byCard
              ? 'No próximo passo você digita o cartão em uma página separada, que fala direto com o PicPay. A SIPAT Online não recebe nem guarda o número.'
              : 'No próximo passo aparece o QR Code, para ler com o app do banco, e o código para copiar e colar. A confirmação costuma sair em segundos.'}
          </p>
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
            : byCard
              ? <button type="button" onClick={onPay} disabled={busy} className={button('signal')}>{busy ? 'Abrindo…' : 'Continuar para o cartão'} <ArrowRight aria-hidden="true" className="size-[18px]" /></button>
              : <button type="button" onClick={onPay} disabled={busy} className={button('signal')}>{busy ? 'Gerando o Pix…' : 'Gerar o Pix'} <ArrowRight aria-hidden="true" className="size-[18px]" /></button>}
      </div>
    </div>
  );
}

/** One way to pay, as a box that is the whole target of the click: a real radio button, so the arrows of the keyboard choose too. */
function Option({ icon: Icon, title, detail, checked, onChoose }: { icon: LucideIcon; title: string; detail: string; checked: boolean; onChoose: () => void }) {
  return (
    <label className="group flex cursor-pointer items-start gap-3.5 rounded-[20px] border-[1.5px] border-line-strong bg-surface p-4 transition-[border-color,background-color,box-shadow] duration-150 hover:bg-canvas has-checked:border-brand has-checked:bg-mint-50 has-focus-visible:ring-4 has-focus-visible:ring-brand/15 has-disabled:cursor-default has-disabled:opacity-60">
      <input type="radio" name="forma-de-pagamento" checked={checked} onChange={onChoose} className="sr-only" />
      <Icon aria-hidden="true" className="mt-0.5 size-6 shrink-0 text-brand" />
      <span className="flex min-w-0 flex-col gap-0.5">
        <span className="text-base font-extrabold">{title}</span>
        <span className="text-sm text-muted">{detail}</span>
      </span>
      <span aria-hidden="true" className="mt-0.5 ml-auto grid size-5 shrink-0 place-items-center rounded-full border-[1.5px] border-line-strong transition-colors duration-150 group-has-checked:border-brand group-has-checked:bg-brand">
        <span className="size-2 scale-0 rounded-full bg-surface transition-[scale] duration-150 ease-out group-has-checked:scale-100" />
      </span>
    </label>
  );
}
