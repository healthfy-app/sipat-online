import { Check, Copy } from 'lucide-react';
import type { RefObject } from 'react';
import { button, errorText, textButton } from '../../components/ui';
import { useCopy } from '../../lib/useCopy';
import { Answer, type Said } from '../Answer';
import { OtherWays } from '../OtherWays';
import type { Order } from '../payment';
import { PixCode } from './PixCode';
import { Title } from '../Title';
import { Waiting } from '../Waiting';
import type { Way } from '../ways';

/**
 * An order waiting for its payment: the Pix to read or copy. The page itself notices when the payment enters; "Já paguei"
 * asks right away. Where the platform takes a card or a boleto too, the way to them is here.
 */
export function Charging({ order, ways, busy, said, onCheck, onRenew, onWay, heading }: {
  order: Order; ways: Way[]; busy: boolean; said: Said | null; onCheck: () => void; onRenew: () => void; onWay: (way: Way) => void;
  heading?: RefObject<HTMLHeadingElement | null>;
}) {
  const [copied, copy] = useCopy();

  return (
    <div className="flex flex-col gap-6 motion-safe:animate-fade">
      <div className="flex flex-wrap items-center gap-7">
        {order.pixCode && <div className="rounded-[20px] bg-white p-3 inset-ring inset-ring-line-strong"><PixCode code={order.pixCode} /></div>}
        <div className="flex min-w-0 flex-[1_1_280px] flex-col gap-3">
          <Title heading={heading}>Pague com Pix</Title>
          <p className="text-base leading-relaxed text-muted">Abra o app do banco, escolha Pix e leia o QR Code, ou copie o código.</p>
          <div className="flex flex-wrap gap-2">
            {/* the field's look at the height of the button beside it; `cn` only joins, so the list is written whole */}
            <input readOnly value={order.pixCode ?? ''} aria-label="Código Pix" onFocus={event => event.target.select()}
              className="h-12 min-w-0 flex-[1_1_200px] rounded-[14px] border-[1.5px] border-line-strong bg-surface px-3.5 font-mono text-sm font-semibold text-ink outline-none transition-[border-color,box-shadow] duration-150 focus:border-brand focus:ring-4 focus:ring-brand/15" />
            <button type="button" onClick={() => void copy(order.pixCode ?? '')} className={button('outline', 'sm', 'h-12')}>
              {copied === 'copied' ? <><Check aria-hidden="true" className="size-[18px] text-brand" />Copiado</> : <><Copy aria-hidden="true" className="size-[18px]" />Copiar código</>}
            </button>
          </div>
          {copied === 'failed' && <p role="alert" className={errorText}>O navegador não deixou copiar. Toque no código para selecionar, e copie.</p>}
        </div>
      </div>

      <Waiting ask="Já paguei" busy={busy} onAsk={onCheck}>Aguardando o pagamento</Waiting>
      <Answer said={said} />

      <div className="flex flex-col text-[15px]">
        <div className="flex flex-wrap items-center gap-x-4">
          <span className="text-muted">O código vale por até 24 horas. O seu venceu?</span>
          <button type="button" disabled={busy} onClick={onRenew} className={textButton}>Gerar um novo código</button>
        </div>
        <OtherWays ways={ways.filter(way => way !== 'pix')} busy={busy} onWay={onWay} />
      </div>
    </div>
  );
}
