import { useState } from 'react';
import { button, textButton } from '../components/ui';
import type { Way } from './ways';

const questions: Record<Way, { ask: string; go: string }> = {
  pix: { ask: 'Quer entrar na hora?', go: 'Pagar com Pix' },
  card: { ask: 'Prefere o cartão de crédito?', go: 'Pagar com cartão' },
  boleto: { ask: 'A empresa paga por boleto?', go: 'Gerar um boleto' },
};

/** What becomes of a boleto left for another way. The card only takes its place when it is charged, on a page of its own. */
const leavings: Record<Exclude<Way, 'boleto'>, { label: string; what: string; go: string; going: string }> = {
  pix: { label: 'Trocar o boleto pelo Pix', what: 'O boleto é cancelado e o Pix entra no lugar dele.', go: 'Trocar para o Pix', going: 'Trocando…' },
  card: { label: 'Trocar o boleto pelo cartão', what: 'Ao enviar o cartão, o boleto é cancelado, mesmo que o banco não autorize a compra.', go: 'Ir para o cartão', going: 'Abrindo…' },
};

/**
 * The other ways to pay the same order, each with its question. Leaving a boleto cancels it, and whoever paid it an hour
 * ago would pay twice: the page asks first.
 */
export function OtherWays({ ways, hasBoleto = false, busy, onWay }: { ways: Way[]; hasBoleto?: boolean; busy: boolean; onWay: (way: Way) => void }) {
  const [to, setTo] = useState<Exclude<Way, 'boleto'> | null>(null);
  if (to) {
    const { label, what, go, going } = leavings[to];
    return (
      <div role="group" aria-label={label} className="flex flex-col gap-4 rounded-[20px] bg-signal-soft p-5 text-signal-ink motion-safe:animate-fade">
        <p className="text-[15px] leading-relaxed font-semibold">
          {what} Se você já pagou o boleto, não troque: o banco leva até 3 dias úteis para confirmar.
        </p>
        <div className="flex flex-wrap gap-3">
          <button type="button" disabled={busy} onClick={() => onWay(to)} className={button('dark', 'sm')}>{busy ? going : go}</button>
          <button type="button" autoFocus disabled={busy} onClick={() => setTo(null)} className={button('outline', 'sm')}>Ficar com o boleto</button>
        </div>
      </div>
    );
  }
  return <>
    {ways.map(way => (
      <div key={way} className="flex flex-wrap items-center gap-x-4">
        <span className="text-muted">{questions[way].ask}</span>
        <button type="button" disabled={busy} onClick={() => (hasBoleto && way !== 'boleto' ? setTo(way) : onWay(way))} className={textButton}>{questions[way].go}</button>
      </div>
    ))}
  </>;
}
