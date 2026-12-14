import { useState } from 'react';
import { button, textButton } from '../components/ui';
import type { Way } from './ways';

const questions: Record<Way, { ask: string; go: string }> = {
  pix: { ask: 'Quer entrar na hora?', go: 'Pagar com Pix' },
  card: { ask: 'Prefere o cartão de crédito?', go: 'Pagar com cartão' },
  boleto: { ask: 'A empresa paga por boleto?', go: 'Gerar um boleto' },
};

/**
 * The other ways to pay the same order, each with its question. A boleto left for the Pix is cancelled, and whoever paid it
 * an hour ago would pay twice: that one asks first. The card cancels it too, but only once there is a card to charge.
 */
export function OtherWays({ ways, hasBoleto = false, busy, onWay }: { ways: Way[]; hasBoleto?: boolean; busy: boolean; onWay: (way: Way) => void }) {
  const [leaving, setLeaving] = useState(false);
  if (leaving) {
    return (
      <div role="group" aria-label="Trocar o boleto pelo Pix" className="flex flex-col gap-4 rounded-[20px] bg-signal-soft p-5 text-signal-ink motion-safe:animate-fade">
        <p className="text-[15px] leading-relaxed font-semibold">
          O boleto é cancelado e o Pix entra no lugar dele. Se você já pagou o boleto, não troque: o banco leva até 3 dias úteis para confirmar.
        </p>
        <div className="flex flex-wrap gap-3">
          <button type="button" disabled={busy} onClick={() => onWay('pix')} className={button('dark', 'sm')}>{busy ? 'Trocando…' : 'Trocar para o Pix'}</button>
          <button type="button" autoFocus disabled={busy} onClick={() => setLeaving(false)} className={button('outline', 'sm')}>Ficar com o boleto</button>
        </div>
      </div>
    );
  }
  return <>
    {ways.map(way => (
      <div key={way} className="flex flex-wrap items-center gap-x-4">
        <span className="text-muted">{questions[way].ask}</span>
        <button type="button" disabled={busy} onClick={() => (way === 'pix' && hasBoleto ? setLeaving(true) : onWay(way))} className={textButton}>{questions[way].go}</button>
      </div>
    ))}
  </>;
}
