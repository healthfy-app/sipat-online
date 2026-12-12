import { ArrowRight, X } from 'lucide-react';
import { useEffect, useId, useRef, useState, type FormEvent } from 'react';
import { isKey, keyFrom, portalAddress, portalDomain } from '../lib/address';
import { button, errorText } from './ui';

/**
 * "Entrar": each company has its own address, so the site asks for it and goes there. The operation's address (ops)
 * is the one reserved name that leads somewhere.
 */
export function EnterDialog({ open, onClose }: { open: boolean; onClose: () => void }) {
  const ref = useRef<HTMLDialogElement>(null);
  const id = useId();
  const [key, setKey] = useState('');
  const [wrong, setWrong] = useState(false);

  useEffect(() => {
    const dialog = ref.current;
    if (!dialog) return;
    if (open && !dialog.open) dialog.showModal();
    if (!open && dialog.open) dialog.close();
  }, [open]);

  const enter = (event: FormEvent) => {
    event.preventDefault();
    const clean = keyFrom(key);
    if (clean !== 'ops' && !isKey(clean)) { setWrong(true); return; }
    window.location.assign(portalAddress(clean));
  };

  return (
    <dialog ref={ref} aria-labelledby={`${id}-title`} onClose={() => { setWrong(false); onClose(); }}
      onClick={event => { if (event.target === event.currentTarget) onClose(); }}
      className="m-auto w-[calc(100%-2rem)] max-w-[460px] rounded-[28px] bg-surface p-0 text-ink shadow-[0_40px_100px_-30px_rgba(7,26,22,0.6)] backdrop:bg-forest-950/60 backdrop:backdrop-blur-[2px] open:motion-safe:animate-dialog motion-safe:backdrop:animate-backdrop">
      <form onSubmit={enter} noValidate className="relative flex flex-col gap-5 p-7 sm:p-8">
        <div className="flex flex-col gap-2 pr-10">
          <h2 id={`${id}-title`} className="font-display text-[28px] font-extrabold leading-tight tracking-[-0.02em]">Entrar na SIPAT Online</h2>
          <p className="text-[15px] leading-relaxed text-muted">Cada empresa tem o próprio endereço. Digite o da sua:</p>
        </div>
        <div className="flex flex-col gap-2">
          <label htmlFor={`${id}-key`} className="sr-only">Endereço da empresa</label>
          <div className="flex h-13 items-center overflow-hidden rounded-[14px] border-[1.5px] border-line-strong bg-surface transition-[border-color,box-shadow] duration-150 focus-within:border-brand focus-within:ring-4 focus-within:ring-brand/15">
            <input id={`${id}-key`} value={key} onChange={event => { setKey(event.target.value); setWrong(false); }} autoComplete="off" autoCapitalize="none" spellCheck={false}
              placeholder="suaempresa" aria-invalid={wrong} aria-describedby={wrong ? `${id}-error` : `${id}-hint`}
              className="h-full min-w-0 flex-1 bg-transparent pr-1 pl-3.5 text-right text-base font-bold text-brand outline-none placeholder:font-semibold placeholder:text-muted/60" />
            <span className="pr-3.5 pl-0.5 font-semibold text-muted">.{portalDomain()}</span>
          </div>
          {wrong
            ? <p id={`${id}-error`} role="alert" className={errorText}>Confira o endereço: use letras, números e hífen.</p>
            : <p id={`${id}-hint`} className="text-[13px] text-muted">Ele está no e-mail de acesso, ou com o RH da empresa.</p>}
        </div>
        <button type="submit" className={button('signal')}>Entrar <ArrowRight aria-hidden="true" className="size-[18px]" /></button>
        <p className="text-center text-sm text-muted">
          É da equipe SIPAT Online? <a href={portalAddress('ops')} className="font-bold text-brand underline-offset-4 hover:underline">Entrar na operação</a>
        </p>
        <button type="button" onClick={onClose} aria-label="Fechar"
          className="absolute top-5 right-5 grid size-10 place-items-center rounded-full text-muted transition-[background-color,color,scale] duration-150 hover:bg-canvas hover:text-ink active:scale-[0.94] focus-visible:outline-2 focus-visible:outline-brand">
          <X aria-hidden="true" className="size-5" />
        </button>
      </form>
    </dialog>
  );
}
