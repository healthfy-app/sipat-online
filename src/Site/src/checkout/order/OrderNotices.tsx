import { ArrowRight, LoaderCircle, MessageCircle } from 'lucide-react';
import { Link } from 'react-router-dom';
import { button, stepTitle } from '../../components/ui';
import { whatsapp } from '../../lib/contact';
import type { Said } from '../Answer';

/** The order on its way to the screen, or why it did not come. */
export function Opening({ said, onRetry }: { said: Said | null; onRetry: () => void }) {
  return (
    <div className="flex min-h-[260px] flex-col items-center justify-center gap-4 text-center" role="status">
      {said ? <><p className="text-base text-muted">{said.text}</p><button type="button" onClick={onRetry} className={button('outline', 'sm')}>Tentar de novo</button></>
        : <><LoaderCircle aria-hidden="true" className="size-9 text-brand motion-safe:animate-spin" /><p className="text-xl font-extrabold">Abrindo o seu pedido…</p></>}
    </div>
  );
}

export function Missing() {
  return (
    <div className="flex flex-col items-start gap-5">
      <div>
        <h1 className={stepTitle}>Nenhum pedido aberto aqui</h1>
        <p className="mt-1.5 text-base leading-relaxed text-muted">Se você já fez o pedido, abra o link que mandamos por e-mail. Se o portal já foi criado, entre pelo endereço da empresa.</p>
      </div>
      <div className="flex flex-wrap gap-3">
        <Link to="/contratar" className={button('signal')}>Contratar <ArrowRight aria-hidden="true" className="size-[18px]" /></Link>
        <a href={whatsapp('Oi, fiz um pedido no site e preciso de ajuda.')} target="_blank" rel="noopener noreferrer" className={button('outline')}><MessageCircle aria-hidden="true" className="size-[18px]" />Falar com a gente</a>
      </div>
    </div>
  );
}

export function Refunded({ number }: { number: string }) {
  return (
    <div className="flex flex-col items-start gap-5">
      <div>
        <h1 className={stepTitle}>Pagamento devolvido</h1>
        <p className="mt-1.5 text-base leading-relaxed text-muted">O pagamento do pedido {number} foi devolvido. Ficou alguma dúvida? Fale com a gente.</p>
      </div>
      <a href={whatsapp(`Oi, preciso de ajuda com o pedido ${number}.`)} target="_blank" rel="noopener noreferrer" className={button('outline')}><MessageCircle aria-hidden="true" className="size-[18px]" />Falar com a gente</a>
    </div>
  );
}
