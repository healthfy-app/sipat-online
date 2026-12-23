import { useEffect, useRef, useState } from 'react';
import { portalDomain } from '../lib/address';
import { sellAt } from '../plans';
import { OrderError, readRenewal, type Renewal } from './payment';

const expiredLink = 'Este link de renovação venceu. Peça outro no painel da empresa.';
const unavailableLink = 'Não foi possível abrir a renovação agora. Tente de novo.';

export type RenewalState = { state: 'loading' } | { state: 'ready'; data: Renewal } | { state: 'refused'; message: string; retry: boolean } | null;

/**
 * Another SIPAT of a company that exists: the link of the company's panel carries a ticket (`?renovar=`), and the server tells
 * what it points to. `onReady` gets what the server said once; `retry` reads it again after a failure on the way.
 */
export function useRenewal(ticket: string | null, onReady: (data: Renewal) => void) {
  const [renewal, setRenewal] = useState<RenewalState>(ticket ? { state: 'loading' } : null);
  const [attempt, setAttempt] = useState(0);
  const ready = useRef(onReady);
  useEffect(() => { ready.current = onReady; });

  useEffect(() => {
    if (!ticket) return;
    let current = true;
    readRenewal(ticket).then(data => {
      if (!current) return;
      // a company of a partner: the prices of this purchase are the partner's, before anything of it is drawn
      if (data.prices) sellAt('revenda', data.prices);
      ready.current(data);
      setRenewal({ state: 'ready', data });
    }, problem => {
      if (!current) return;
      // only a ticket the server calls invalid or ended is "venceu"; a failure on the way (offline, 5xx) can be tried again
      const ended = problem instanceof OrderError && problem.code.startsWith('order.renewal');
      setRenewal({ state: 'refused', message: ended ? expiredLink : unavailableLink, retry: !ended });
    });
    return () => { current = false; sellAt('cliente'); };
  }, [ticket, attempt]);

  const retry = () => { setRenewal({ state: 'loading' }); setAttempt(attempt + 1); };
  // without a ticket there is no renewal, whatever was read before: "Contratar uma nova SIPAT" leaves it on the same page
  const shown = ticket ? renewal : null;
  return { renewal: shown, fixed: shown?.state === 'ready' ? shown.data : null, retry };
}

/** The company and the address of a renewal: fixed, shown instead of the fields that would change them. */
export function RenewalCompany({ renewal }: { renewal: Renewal }) {
  return (
    <dl className="flex flex-col gap-1 rounded-[20px] bg-canvas px-5 py-4 text-[15px]">
      <div className="flex flex-wrap gap-x-2"><dt className="text-muted">Empresa:</dt><dd className="font-bold [overflow-wrap:anywhere]">{renewal.company}</dd></div>
      <div className="flex flex-wrap gap-x-2"><dt className="text-muted">Endereço:</dt><dd className="font-bold [overflow-wrap:anywhere]">{renewal.key}.{portalDomain()}</dd></div>
    </dl>
  );
}
