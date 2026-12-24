import { LogIn } from 'lucide-react';
import { useState } from 'react';
import type { SignupReceipt, SignupStanding } from '@/api';
import { cn } from '@/lib/utils';
import { quietOnGreen, yellowButton } from '@/signup/look';
import { say } from '@/signup/signupTalk';

/** The way in once let in (checking first while not), and the way back to the form. */
export function WaitingActions({ standing, answer, ask, sentLogin, password, onEnter, onStartOver, onAnother }: {
  standing: SignupStanding; answer: SignupReceipt | null; ask: () => Promise<SignupReceipt>; sentLogin: string; password: boolean;
  onEnter: (login: string) => Promise<void>; onStartOver: () => void; onAnother: () => void;
}) {
  const [note, setNote] = useState('');
  const [busy, setBusy] = useState(false);

  const press = async () => {
    setBusy(true);
    setNote('');
    try {
      const now = standing === 'pending' ? await ask() : answer;
      if (now?.status === 'approved') await onEnter(now.login ?? sentLogin);
      else if (now?.status === 'pending') setNote('Ainda não liberaram. Esta tela continua olhando por você.');
    } catch (error) { setNote(say(error)); } finally { setBusy(false); }
  };

  return <>
    {note && <p className="m-0 text-center text-base leading-snug font-semibold text-signal" role="status">{note}</p>}
    {standing === 'refused'
      ? <button className={yellowButton} onClick={onStartOver} type="button">Fazer outro cadastro</button>
      : <button aria-busy={busy} className={cn(yellowButton, 'relative overflow-hidden')} disabled={busy} onClick={() => void press()} type="button">
        {/* let in: a light passes over the way in, from time to time */}
        {standing === 'approved' && <span aria-hidden="true" className="pointer-events-none absolute inset-y-0 left-0 hidden w-1/4 bg-linear-to-r from-transparent via-white/60 to-transparent motion-safe:block motion-safe:animate-shine" />}
        {standing === 'approved' ? <><LogIn aria-hidden="true" />{busy ? 'Entrando…' : password ? 'Entrar agora' : 'Ir para o login'}</> : busy ? 'Conferindo…' : 'Entrar quando liberar'}
      </button>}
    <button className={quietOnGreen} onClick={onAnother} type="button">Cadastrar outra pessoa neste aparelho</button>
  </>;
}
