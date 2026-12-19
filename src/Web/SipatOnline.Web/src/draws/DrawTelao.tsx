import { X } from 'lucide-react';
import { useEffect } from 'react';
import { getCompanyAdministrationId } from '@/api';
import { StageBackdrop } from '@/ranking/Stage';
import { DrawInvite } from './DrawInvite';
import DrawStage from './DrawStage';

/** The operation's pages of a company: there the address on screen is the operation's, not the one the participants use. */
const operationPage = /^\/platform\//;

/**
 * A draw on the big screen, for who manages it: over the whole window, on the company's stage, the same screen each
 * participant has on the phone. While it waits it shows the code that brings the room in. Esc closes it.
 */
export default function DrawTelao({ id, onClose }: { id: string; onClose: () => void }) {
  useEffect(() => {
    const close = (event: KeyboardEvent) => { if (event.key === 'Escape') onClose(); };
    window.addEventListener('keydown', close);
    return () => window.removeEventListener('keydown', close);
  }, [onClose]);
  const ownAddress = !getCompanyAdministrationId() && !operationPage.test(window.location.pathname);
  const invite = ownAddress ? <DrawInvite address={`${window.location.origin}/learning/sorteio/${id}`} /> : undefined;

  return <div aria-label="Sorteio no telão" aria-modal="true" className="fixed inset-0 isolate z-50 overflow-hidden bg-(--rank-deep) font-rank text-base leading-normal text-white" role="dialog">
    <StageBackdrop />
    <div className="absolute inset-0 overflow-y-auto">
      <div className="mx-auto w-full max-w-6xl px-4 pt-5 pb-16 sm:px-6 lg:px-8 lg:pt-8">
        <header className="flex items-center justify-between gap-4">
          <span className="inline-flex min-w-0 items-center gap-3 text-sm font-semibold text-white/75">
            <img alt="SIPAT Online" className="size-11 shrink-0 rounded-xl bg-white object-contain p-1.5" height={44} src="/favicon.svg" width={44} />
            <span className="truncate">Sorteio no telão</span>
          </span>
          <button aria-label="Fechar o telão" autoFocus className="m-0 grid size-11 shrink-0 cursor-pointer place-items-center rounded-full border-0 bg-white/10 p-0 text-white ring-1 ring-white/15 transition-[background-color,transform] duration-150 ring-inset hover:bg-white/20 active:scale-[0.96] focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-(--rank-tint)"
            onClick={onClose} title="Fechar (Esc)" type="button">
            <X aria-hidden="true" className="size-5" />
          </button>
        </header>
        <DrawStage id={id} invite={invite} source="admin" />
      </div>
    </div>
  </div>;
}
