import { useState } from 'react';
import { Link, useLocation } from 'react-router-dom';
import { orderPage } from '../checkout/ticket';
import { adsChoice, chooseAds, measuresAds } from '../lib/ads';
import { privacyPage } from '../lib/company';
import { button } from './ui';

/**
 * Asks whether the site may measure its ads, with "no" as easy as "yes". It never covers the page and stays away from the
 * purchase, where it would sit over the button that pays.
 */
export function AdsNotice() {
  const { pathname } = useLocation();
  const [asking, setAsking] = useState(() => measuresAds && adsChoice() === null);
  // the privacy page has the same question in its text, and may have answered it
  if (!asking || adsChoice() !== null || pathname === '/contratar' || pathname === orderPage || pathname === privacyPage) return null;
  const answer = (choice: 'yes' | 'no') => { chooseAds(choice); setAsking(false); };
  return (
    <section aria-label="Medição de anúncios" className="fixed inset-x-3 bottom-3 z-40 flex flex-col gap-4 rounded-[22px] bg-surface p-5 text-ink shadow-[0_24px_60px_-20px_rgba(7,26,22,0.45)] ring-1 ring-hairline motion-safe:animate-step-next sm:right-auto sm:left-5 sm:bottom-5 sm:max-w-[400px]">
      <p className="text-[15px] leading-relaxed text-ink-soft">Podemos usar cookies do Google para saber quais anúncios trazem visitas e compras? <Link to={privacyPage} className="font-bold text-brand underline underline-offset-4">Privacidade</Link></p>
      <div className="grid grid-cols-2 gap-2.5">
        <button type="button" onClick={() => answer('no')} className={button('outline', 'sm')}>Não permitir</button>
        <button type="button" onClick={() => answer('yes')} className={button('outline', 'sm')}>Permitir</button>
      </div>
    </section>
  );
}

/** The same question inside the privacy notice, where an answer given before can be changed. */
export function AdsAnswer() {
  const [choice, setChoice] = useState(adsChoice);
  const next = choice === 'yes' ? 'no' : 'yes';
  return (
    <div className="flex flex-wrap items-center gap-x-4 gap-y-3">
      <p role="status" className="font-semibold text-ink">{choice === 'yes' ? 'Você permitiu a medição.' : 'A medição está desligada neste aparelho.'}</p>
      <button type="button" onClick={() => { chooseAds(next); setChoice(next); }} className={button('outline', 'sm')}>{next === 'no' ? 'Desligar a medição' : 'Permitir a medição'}</button>
    </div>
  );
}
