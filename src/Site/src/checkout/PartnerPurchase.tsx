import { Handshake, LoaderCircle, TriangleAlert } from 'lucide-react';
import { useCallback, useEffect, useState } from 'react';
import { button } from '../components/ui';
import { sellAt } from '../plans';
import { OrderError, readPartnerPurchase } from './payment';

type Link = { state: 'loading' } | { state: 'known'; partner: string } | { state: 'expired' } | { state: 'unanswered' };

/** Only a link the server calls invalid or ended is "venceu"; a failure on the way (offline, 429, 5xx) can be tried again. */
export const isExpiredPartnerLink = (problem: unknown) => problem instanceof OrderError && problem.code === 'order.partner.invalid';

/**
 * A new company bought by a partner: the link of the partner's panel carries a ticket (`parceiro=`), and the server says
 * whose it is. While the partner is known the page sells at the partner's table; `ticket` is what goes with the order, and
 * it is null for a link that expired, which buys at the site's price like anyone. `waiting` says the server has not
 * answered about the link yet: until it does, the purchase cannot be paid.
 */
export function usePartnerPurchase(asked: string | null) {
  const [answer, setAnswer] = useState<{ asked: string | null; link: Link }>({ asked, link: { state: 'loading' } });
  // another link in the same page: nothing of the one before is shown or sent while the server does not answer
  if (answer.asked !== asked) setAnswer({ asked, link: { state: 'loading' } });
  const link: Link = answer.asked === asked ? answer.link : { state: 'loading' };
  const setLink = useCallback((next: Link) => setAnswer({ asked, link: next }), [asked]);
  const [attempt, setAttempt] = useState(0);
  useEffect(() => {
    if (!asked) return;
    let current = true;
    readPartnerPurchase(asked).then(({ partner, prices }) => {
      if (!current) return;
      sellAt('revenda', prices);
      setLink({ state: 'known', partner });
    }, problem => { if (current) setLink({ state: isExpiredPartnerLink(problem) ? 'expired' : 'unanswered' }); });
    return () => { current = false; sellAt('cliente'); };
  }, [asked, attempt, setLink]);

  const retry = () => { setLink({ state: 'loading' }); setAttempt(attempt + 1); };
  return {
    ticket: asked && link.state === 'known' ? asked : null,
    waiting: asked !== null && (link.state === 'loading' || link.state === 'unanswered'),
    notice: asked ? <PartnerNotice link={link} onRetry={retry} /> : null,
  };
}

function PartnerNotice({ link, onRetry }: { link: Link; onRetry: () => void }) {
  if (link.state === 'loading') {
    return (
      <p role="status" className="flex items-center gap-2 text-sm font-semibold text-muted">
        <LoaderCircle aria-hidden="true" className="size-4 motion-safe:animate-spin" />Abrindo o link do parceiro…
      </p>
    );
  }
  if (link.state === 'known') {
    return (
      <p role="status" className="flex items-center gap-3 rounded-[18px] bg-forest-900 p-4 text-sm leading-relaxed text-white motion-safe:animate-caption">
        <span className="grid size-10 shrink-0 place-items-center rounded-2xl bg-signal text-forest-900"><Handshake aria-hidden="true" className="size-5" /></span>
        <span><strong className="block text-[15px]">Compra do parceiro {link.partner}</strong><span className="text-moss-125">Preços da tabela de revenda. Preencha os dados do seu cliente: a empresa nasce no seu painel.</span></span>
      </p>
    );
  }
  return (
    <div role="alert" className="flex items-start gap-3 rounded-[18px] bg-signal-soft p-4 text-sm leading-relaxed text-signal-ink">
      <TriangleAlert aria-hidden="true" className="mt-0.5 size-5 shrink-0" />
      {link.state === 'expired'
        ? <p><strong>Este link de compra do parceiro venceu.</strong> Peça outro no painel do parceiro: por aqui a compra sai pelo preço do site e a empresa não entra no seu painel.</p>
        : (
          <div className="flex flex-col items-start gap-2.5">
            <p><strong>Não foi possível abrir o link do parceiro agora.</strong> Tente de novo antes de pagar.</p>
            <button type="button" onClick={onRetry} className={button('outline', 'sm')}>Tentar de novo</button>
          </div>
        )}
    </div>
  );
}
