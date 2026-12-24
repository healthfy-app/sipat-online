import { ArrowDown, Check, Copy, FileDown, LoaderCircle, ReceiptText } from 'lucide-react';
import { useState, type ReactNode, type RefObject } from 'react';
import { button, errorText, textButton } from '../../components/ui';
import { cn } from '../../lib/cn';
import { useCopy } from '../../lib/useCopy';
import { save } from '../../quote/deliver';
import { Answer, type Said } from '../Answer';
import { BarCode } from './BarCode';
import { dayText, weekday } from '../days';
import { money } from '../money';
import { OtherWays } from '../OtherWays';
import { boletoFile, type Order, type Slip } from '../payment';
import { Title } from '../Title';
import { Waiting } from '../Waiting';
import type { Way } from '../ways';

/**
 * An order waiting for its boleto: the bar code to read off the screen, the line to copy and the file to send to whoever
 * pays the company's bills. The bank takes days to tell, so nothing here holds the buyer: the password is created under
 * it, and the top says so ("onAccess"). One that can no longer be paid gives its place to another.
 */
export function BoletoPending({ order, ways, busy, said, onCheck, onWay, onAccess, heading }: {
  order: Order; ways: Way[]; busy: Way | 'check' | null; said: Said | null; onCheck: () => void; onWay: (way: Way) => void; onAccess?: () => void;
  heading?: RefObject<HTMLHeadingElement | null>;
}) {
  const slip = order.boleto;
  const others = ways.filter(way => way !== 'boleto');
  if (!slip || slip.over) {
    return (
      <div className="flex flex-col items-start gap-5 motion-safe:animate-fade">
        <div>
          <Title heading={heading}>Este boleto não vale mais</Title>
          <p className="mt-1.5 text-base leading-relaxed text-muted">
            O prazo dele terminou ou ele foi cancelado. O pedido continua o mesmo: {ways.includes('boleto') ? 'é só gerar outro' : ways.length > 0 ? 'pague de outra forma' : 'fale com a gente no WhatsApp'}.
            {' '}<strong className="text-ink">Se você já pagou, não pague de novo</strong>: o banco leva até 3 dias úteis para confirmar.
          </p>
        </div>
        <Answer said={said} />
        {ways.includes('boleto') && (
          <button type="button" disabled={busy !== null} onClick={() => onWay('boleto')} className={button('signal')}>
            <ReceiptText aria-hidden="true" className="size-[18px]" />{busy === 'boleto' ? 'Gerando o boleto…' : 'Gerar outro boleto'}
          </button>
        )}
        <div className="flex flex-col text-[15px]"><OtherWays ways={others} busy={busy !== null} onWay={onWay} /></div>
      </div>
    );
  }

  return (
    <div className="flex flex-col gap-6 motion-safe:animate-fade">
      <div>
        <Title heading={heading}>{slip.overdue ? 'O boleto venceu, e ainda dá para pagar' : heading ? 'O seu boleto está pronto' : 'Falta pagar o boleto'}</Title>
        <p className="mt-1.5 text-base leading-relaxed text-muted">
          {slip.overdue && slip.lastDay
            ? <>O banco aceita até <strong className="text-ink">{dayText(slip.lastDay)}</strong>, pelo mesmo valor. Leia o código de barras com o app do banco ou copie a linha digitável.</>
            : <>No app do banco, leia o código de barras ou copie a linha digitável. O boleto também foi para <strong className="[overflow-wrap:anywhere] text-ink">{order.email}</strong>.</>}
        </p>
        {onAccess && (
          <button type="button" onClick={onAccess} className={cn(textButton, 'mt-1.5 inline-flex items-center gap-2 text-left text-base')}>
            Crie a senha agora, sem esperar o banco<ArrowDown aria-hidden="true" className="size-[18px] shrink-0" />
          </button>
        )}
      </div>
      <Paper order={order} slip={slip} />
      <Actions order={order} slip={slip} />
      <Waiting ask="Já paguei" busy={busy !== null} onAsk={onCheck}>Aguardando o banco confirmar</Waiting>
      <Answer said={said} />
      {others.length > 0 && <div className="flex flex-col text-[15px]"><OtherWays ways={others} hasBoleto busy={busy !== null} onWay={onWay} /></div>}
    </div>
  );
}

/** The boleto as paper: white in the dark theme too, for the code to be read. */
function Paper({ order, slip }: { order: Order; slip: Slip }) {
  return (
    <div data-theme="light" className="flex flex-col gap-5 rounded-[22px] bg-white p-5 text-ink inset-ring inset-ring-line-strong sm:p-6">
      <dl className="grid grid-cols-2 gap-x-6 gap-y-4 sm:grid-cols-[auto_auto_minmax(0,1fr)] sm:gap-x-10">
        <Fact label="Vencimento" detail={weekday(slip.dueOn)}>{dayText(slip.dueOn)}</Fact>
        <Fact label="Valor">{money(order.value)}</Fact>
        <Fact label="Pagador" className="max-sm:col-span-2">{order.company}</Fact>
      </dl>
      <div className="flex flex-col gap-3 border-t border-dashed border-line-strong pt-5">
        {slip.bars && <BarCode digits={slip.bars} />}
        <p className="font-mono text-[15px] leading-relaxed font-semibold tracking-tight break-words select-all">{slip.text}</p>
      </div>
    </div>
  );
}

function Fact({ label, detail, className, children }: { label: string; detail?: string; className?: string; children: ReactNode }) {
  return (
    <div className={className}>
      <dt className="text-[13px] font-semibold text-muted">{label}</dt>
      <dd className="mt-0.5 text-[17px] leading-snug font-extrabold break-words tabular-nums">{children}</dd>
      {detail && <dd className="text-[13px] text-muted">{detail}</dd>}
    </div>
  );
}

/** The two ways the boleto leaves the page. The file comes from the gateway when it is asked for, and may take a moment to exist. */
function Actions({ order, slip }: { order: Order; slip: Slip }) {
  const [copied, copy] = useCopy();
  const [loading, setLoading] = useState(false);
  const [refusal, setRefusal] = useState<string | null>(null);
  const download = async () => {
    setLoading(true);
    setRefusal(null);
    try {
      save(new File([await boletoFile(order.ticket)], `boleto-${order.number}.pdf`, { type: 'application/pdf' }));
    } catch (problem) {
      setRefusal(problem instanceof Error ? problem.message : null);
    } finally {
      setLoading(false);
    }
  };
  return (
    <div className="-mt-1 flex flex-col gap-3">
      <div className="grid gap-3 sm:flex sm:flex-wrap">
        <button type="button" onClick={() => void copy(slip.line)} className={button('outline', 'sm')}>
          {copied === 'copied' ? <><Check aria-hidden="true" className="size-[18px] text-brand" />Linha copiada</> : <><Copy aria-hidden="true" className="size-[18px]" />Copiar a linha digitável</>}
        </button>
        <button type="button" onClick={() => void download()} disabled={loading} className={button('outline', 'sm')}>
          {loading ? <LoaderCircle aria-hidden="true" className="size-[18px] motion-safe:animate-spin" /> : <FileDown aria-hidden="true" className="size-[18px]" />}Baixar o PDF
        </button>
      </div>
      {copied === 'failed' && <p role="alert" className={errorText}>O navegador não deixou copiar. Toque nos números do boleto para selecionar, e copie.</p>}
      {refusal && <p role="alert" className={errorText}>{refusal}</p>}
    </div>
  );
}
