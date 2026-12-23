import { QrCode } from 'lucide-react';
import { lazy, Suspense, useState } from 'react';
import { reloadForNewVersion } from '@/lib/newVersion';
import { cn } from '@/lib/utils';
import { floor } from '@/signup/formPieces';
import type { PromotedCompany } from './cardContent';

// the poster (its drawing, the QR Code and the print) comes only when it is asked for: the menu goes on every page
const PromoteCardDialog = lazy(() => import('./PromoteCardDialog').catch(reloadForNewVersion));

/**
 * The button that hands out the company's address: a QR Code on the poster of the company, to send on the phone, show
 * on a screen or print for the wall. `load` says whose company it is when it is opened.
 */
export function PromoteButton({ load, className }: { load: () => Promise<PromotedCompany>; className?: string }) {
  const [open, setOpen] = useState(false);
  return <>
    <button className={cn('group relative isolate mt-3 flex w-full shrink-0 cursor-pointer items-center gap-3 overflow-hidden rounded-xl border-0 bg-forest px-3 py-2.5 text-left text-white',
      'transition-transform duration-150 active:scale-[0.98] focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-signal', className)}
      onClick={() => setOpen(true)} type="button">
      {floor}
      <span aria-hidden="true" className="grid size-10 shrink-0 place-items-center rounded-lg border-2 border-signal bg-white text-forest-deep transition-transform duration-200 group-hover:scale-105">
        <QrCode className="size-5.5" />
      </span>
      <span className="grid min-w-0 gap-0.5">
        <strong className="text-sm leading-tight font-semibold">Divulgar a plataforma</strong>
        <span className="text-xs leading-tight text-white/75">QR Code e cartaz da empresa</span>
      </span>
    </button>
    {open && <Suspense fallback={null}><PromoteCardDialog load={load} onClose={() => setOpen(false)} /></Suspense>}
  </>;
}
