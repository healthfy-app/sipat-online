import { Check, Copy } from 'lucide-react';
import { useEffect, useMemo, useState } from 'react';
import { qrMatrix, qrPath } from '@/signup/qr';

/**
 * The way in for the room, on the big screen while the draw waits: a code to point the phone at, which opens this
 * draw's screen for each one (after they sign in), and the same address to copy and send.
 */
export function DrawInvite({ address }: { address: string }) {
  const matrix = useMemo(() => { try { return qrMatrix(address); } catch { return null; } }, [address]);
  const [copied, setCopied] = useState(false);
  useEffect(() => {
    if (!copied) return undefined;
    const back = window.setTimeout(() => setCopied(false), 2200);
    return () => window.clearTimeout(back);
  }, [copied]);
  const copy = async () => {
    try { await navigator.clipboard.writeText(address); setCopied(true); } catch { /* no clipboard: the code is still there */ }
  };

  return <aside className="flex w-full max-w-xl items-center gap-4 rounded-3xl bg-white/[0.06] p-4 text-left ring-1 ring-white/10 ring-inset sm:gap-5 sm:p-5">
    {matrix && <svg aria-label="Código para abrir o sorteio no celular" className="size-28 shrink-0 rounded-2xl bg-white p-2 text-forest-deep sm:size-32" role="img" shapeRendering="crispEdges" viewBox={`0 0 ${matrix.length} ${matrix.length}`}>
      <path d={qrPath(matrix)} fill="currentColor" />
    </svg>}
    <div className="grid min-w-0 flex-1 gap-2">
      <strong className="font-display text-lg leading-tight font-bold text-white">Acompanhe pelo celular</strong>
      <span className="text-[0.9375rem] leading-snug text-white/70">Aponte a câmera para o código. O cronômetro e os ganhadores aparecem no celular no mesmo instante que aqui.</span>
      <button className="m-0 inline-flex min-h-10 cursor-pointer items-center gap-2 justify-self-start rounded-full border-0 bg-white/10 px-4 font-display text-sm font-bold text-white ring-1 ring-white/20 transition-[background-color,transform] duration-150 ring-inset hover:bg-white/15 active:scale-[0.97] focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-(--rank-tint)"
        onClick={copy} type="button">
        {copied ? <Check aria-hidden="true" className="size-4 text-mint" /> : <Copy aria-hidden="true" className="size-4" />}
        <span aria-live="polite">{copied ? 'Link copiado' : 'Copiar o link'}</span>
      </button>
    </div>
  </aside>;
}
