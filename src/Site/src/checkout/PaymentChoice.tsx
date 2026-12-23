import { ArrowLeft, ArrowRight, CreditCard, Info, MessageCircle, QrCode, ReceiptText, type LucideIcon } from 'lucide-react';
import type { RefObject } from 'react';
import { button, errorText, stepTitle } from '../components/ui';
import { cn } from '../lib/cn';
import { whatsapp } from '../lib/contact';
import { largest, type PlanName } from '../plans';
import { PaymentsUnreachable } from './PaymentsUnreachable';
import type { Way } from './ways';

interface WayText { icon: LucideIcon; title: string; detail: string; alone: string; lead: string; next: string; go: string; going: string }

const atOnce = 'Assim que o pagamento for aprovado, você cria a senha e o portal entra no ar.';
const renewedAtOnce = 'Assim que o pagamento for aprovado, a sua SIPAT abre de novo por 30 dias.';
const renewedBoleto = { lead: 'Com o boleto gerado, a nossa equipe pode liberar a renovação antes da compensação. Se não liberar, ela abre quando o banco confirmar.', next: 'O boleto sai no nome e no CNPJ da empresa, com PDF e linha digitável. A renovação abre quando o banco confirmar o pagamento, ou antes, se a nossa equipe liberar.' };

/** What each way is, what happens next and what the button does. */
const texts: Record<Way, WayText> = {
  pix: {
    icon: QrCode, title: 'Pix', detail: 'Aprovado em segundos', alone: 'Pague com Pix', lead: atOnce,
    next: 'No próximo passo aparece o QR Code, para ler com o app do banco, e o código para copiar e colar. A confirmação costuma sair em segundos.',
    go: 'Gerar o Pix', going: 'Gerando o Pix…',
  },
  card: {
    icon: CreditCard, title: 'Cartão de crédito', detail: 'À vista, no crédito', alone: 'Pague com cartão', lead: atOnce,
    next: 'No próximo passo você abre a página do Asaas, que processa o pagamento, e digita o cartão lá. A SIPAT Online não recebe nem guarda o número.',
    go: 'Continuar para o cartão', going: 'Preparando…',
  },
  boleto: {
    icon: ReceiptText, title: 'Boleto', detail: 'No CNPJ da empresa', alone: 'Pague por boleto', lead: 'Com o boleto gerado, você já cria a senha. Não precisa esperar o banco.',
    next: 'O boleto sai no nome e no CNPJ da empresa, com PDF e linha digitável. Depois que você cria a senha, a nossa equipe libera o portal e avisa por e-mail.',
    go: 'Gerar o boleto', going: 'Gerando o boleto…',
  },
};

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
  const lead = renewal ? (way === 'boleto' ? renewedBoleto.lead : renewedAtOnce) : texts[way].lead;
  const next = renewal && way === 'boleto' ? renewedBoleto.next : texts[way].next;
  return (
    <div className={cn('flex flex-col gap-5', className)}>
      <div>
        <h1 ref={heading} tabIndex={-1} className={stepTitle}>{off ? 'Feche a compra com a gente' : choosing || unasked ? 'Como você quer pagar?' : alone}</h1>
        {!off && !unasked && <p className="mt-1.5 text-base text-muted">{lead}</p>}
      </div>
      {choosing && (
        <fieldset disabled={busy} className={cn('grid min-w-0 gap-3', ways.length > 2 ? 'sm:grid-cols-3' : 'sm:grid-cols-2')}>
          <legend className="sr-only">Forma de pagamento</legend>
          {ways.map(item => <Option key={item} text={texts[item]} tall={ways.length > 2} checked={item === way} onChoose={() => onWay(item)} />)}
        </fieldset>
      )}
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
      <div className="flex flex-wrap gap-3">
        <button type="button" onClick={onBack} className={button('outline')}><ArrowLeft aria-hidden="true" className="size-[18px]" />Voltar</button>
        {proposal
          ? <a href={whatsapp(`Oi, somos ${people.toLocaleString('pt-BR')} pessoas e queremos uma proposta do plano ${plan}.`)} target="_blank" rel="noopener noreferrer" className={button('signal')}><MessageCircle aria-hidden="true" className="size-[18px]" />Pedir a proposta</a>
          : off
            ? <a href={whatsapp(`Oi, quero contratar o plano ${plan} para ${people.toLocaleString('pt-BR')} pessoas.`)} target="_blank" rel="noopener noreferrer" className={button('signal')}><MessageCircle aria-hidden="true" className="size-[18px]" />Contratar pelo WhatsApp</a>
            : unasked ? null
            : <button type="button" onClick={onPay} disabled={busy || held} className={button('signal')}>{busy ? going : go} <ArrowRight aria-hidden="true" className="size-[18px]" /></button>}
      </div>
    </div>
  );
}

/**
 * One way to pay, as a box that is the whole target of the click: a real radio button, so the arrows of the keyboard
 * choose too. Three side by side are narrow, so each stands its text under the icon ("tall"); on a phone all are lines.
 */
function Option({ text: { icon: Icon, title, detail }, tall, checked, onChoose }: { text: WayText; tall: boolean; checked: boolean; onChoose: () => void }) {
  return (
    <label className={cn('group flex cursor-pointer items-start gap-3.5 rounded-[20px] border-[1.5px] border-line-strong bg-surface p-4 transition-[border-color,background-color,box-shadow] duration-150 hover:bg-canvas has-checked:border-brand has-checked:bg-mint-50 has-focus-visible:ring-4 has-focus-visible:ring-brand/15 has-disabled:cursor-default has-disabled:opacity-60',
      tall && 'sm:flex-wrap')}>
      <input type="radio" name="forma-de-pagamento" checked={checked} onChange={onChoose} className="sr-only" />
      <Icon aria-hidden="true" className="mt-0.5 size-6 shrink-0 text-brand" />
      <span className={cn('flex min-w-0 flex-col gap-0.5', tall && 'sm:order-last sm:w-full')}>
        <span className="text-base font-extrabold">{title}</span>
        <span className="text-sm text-muted">{detail}</span>
      </span>
      <span aria-hidden="true" className="mt-0.5 ml-auto grid size-5 shrink-0 place-items-center rounded-full border-[1.5px] border-line-strong transition-colors duration-150 group-has-checked:border-brand group-has-checked:bg-brand">
        <span className="size-2 scale-0 rounded-full bg-surface transition-[scale] duration-150 ease-out group-has-checked:scale-100" />
      </span>
    </label>
  );
}
