import { LogIn } from 'lucide-react';
import { useCallback, useEffect, useEffectEvent, useRef, useState } from 'react';
import { ApiError, getSignupStatus, type SignupReceipt, type SignupStanding, type TenantBranding } from '@/api';
import { cn } from '@/lib/utils';
import { Cracha } from './Cracha';
import { isSharedDevice, type Draft, type Sent } from './draft';
import { heading, quietOnGreen, typeface, yellowButton } from './look';
import { Floor } from './SignupStage';
import { firstName } from './signupSteps';
import { say } from './signupTalk';

/** How long until the waiting screen asks again: often at first, when someone is probably looking at it, then less. */
const pause = (since: number) => (since < 60_000 ? 4_000 : since < 600_000 ? 8_000 : 20_000);
/** On a device several people use, the badge of one does not stay on screen for the next. */
const sharedSeconds = 60;

export default function WaitingScreen({ sent, draft, tenant, password, atLogin, onEnter, onAnother, onStartOver }: {
  sent: Sent; draft: Draft; tenant: TenantBranding; password: boolean;
  /** Asked without a link, from the login page. */
  atLogin: boolean;
  onEnter: (login: string) => Promise<void>; onAnother: () => void; onStartOver: () => void;
}) {
  const [answer, setAnswer] = useState<SignupReceipt | null>(null);
  const [note, setNote] = useState('');
  const [busy, setBusy] = useState(false);
  const shared = isSharedDevice();
  const [left, setLeft] = useState(sharedSeconds);
  const standing: SignupStanding = answer?.status ?? 'pending';
  const settled = answer !== null && answer.status !== 'pending';

  const ask = useCallback(async () => {
    const now = await getSignupStatus(sent.receipt);
    setAnswer(now);
    return now;
  }, [sent.receipt]);

  // asks while it is undecided; what it does with the answer does not restart it
  const startOver = useEffectEvent(onStartOver);
  useEffect(() => {
    if (settled) return;
    let timer = 0;
    let over = false;
    const start = Date.now();
    const next = () => { timer = window.setTimeout(() => void look(), pause(Date.now() - start)); };
    const look = async () => {
      window.clearTimeout(timer);
      if (document.visibilityState === 'hidden') { next(); return; }
      try { await ask(); } catch (error) {
        // the request is of nobody here any more (it waited too long): the form again
        if (error instanceof ApiError && error.status === 404 && !over) { startOver(); return; }
      }
      if (!over) next();
    };
    const seen = () => { if (document.visibilityState === 'visible') void look(); };
    void look();
    document.addEventListener('visibilitychange', seen);
    return () => { over = true; window.clearTimeout(timer); document.removeEventListener('visibilitychange', seen); };
  }, [ask, settled]);

  useEffect(() => {
    if (!shared) return;
    const timer = window.setInterval(() => setLeft(value => value - 1), 1000);
    return () => window.clearInterval(timer);
  }, [shared]);
  useEffect(() => { if (shared && left <= 0) onAnother(); }, [shared, left, onAnother]);

  const press = async () => {
    setBusy(true);
    setNote('');
    try {
      const now = standing === 'pending' ? await ask() : answer;
      if (now?.status === 'approved') await onEnter(now.login ?? sent.login);
      else if (now?.status === 'pending') setNote('Ainda não liberaram. Esta tela continua olhando por você.');
    } catch (error) { setNote(say(error)); } finally { setBusy(false); }
  };

  const name = answer?.name ?? sent.name;
  const login = answer?.login ?? sent.login;
  const place = [answer?.sector ?? sent.sector, answer?.unit ?? sent.unit].filter(Boolean).join(' · ');
  const title = standing === 'approved' ? `Tudo certo, ${firstName(name)}` : standing === 'refused' ? 'Cadastro não liberado' : `Cadastro enviado, ${firstName(name)}`;
  const text = standing === 'approved' ? 'O seu acesso está liberado. Guarde o login do crachá e a senha que você criou.'
    : standing === 'refused' ? `A empresa não liberou este cadastro. Fale com o RH${atLogin ? '' : ' ou com quem enviou o link'}.`
      : 'Você está na lista de espera. Assim que a empresa liberar, esta tela avisa sozinha.';
  const head = useRef<HTMLHeadingElement>(null);
  useEffect(() => { window.scrollTo(0, 0); head.current?.focus({ preventScroll: true }); }, [standing]);

  return (
    <div className={cn('relative isolate z-[21] -mt-1 flex min-h-dvh flex-col overflow-clip bg-forest text-white lg:bg-[radial-gradient(80%_110%_at_50%_0%,var(--color-fern-627)_0%,var(--color-forest)_48%,var(--color-forest-deep)_100%)]', typeface)} id="app-content" tabIndex={-1}>
      <Floor />
      <div className="mx-auto flex w-full max-w-md flex-1 flex-col px-5">
        <Cracha className="origin-top motion-safe:animate-hang" sways={standing === 'pending'} company={tenant.tenantName} login={standing === 'refused' ? null : login || null} logo={tenant.logoReference} name={name}
          picture={draft.picture} place={place} state={standing} />
        <div aria-live="polite" className="grid gap-2.5 pt-7 text-center motion-safe:*:animate-arrive *:[animation-delay:500ms] *:nth-2:[animation-delay:580ms] *:nth-3:[animation-delay:660ms]" key={standing}>
          <h1 className={cn(heading, 'text-[1.75rem] leading-[1.2] font-bold tracking-[-0.015em] text-balance text-white outline-none!')} ref={head} tabIndex={-1}>{title}</h1>
          <p className="m-0 text-[1.0625rem] leading-relaxed text-balance text-moss-102">{text}</p>
          {standing === 'pending' && login && <p className="m-0 text-base leading-relaxed text-balance text-moss-102">Pode fechar se quiser: depois é só entrar com o login <strong className="wrap-anywhere text-white">{login}</strong> e a sua senha.</p>}
        </div>
        {/* on a short screen the badge goes by under the button, which stays in sight */}
        <div className="sticky bottom-0 z-20 -mx-5 mt-auto grid gap-2 bg-[linear-gradient(to_top,var(--color-forest)_calc(100%-1.5rem),--alpha(var(--color-forest)/0%))] px-5 pt-7 pb-[max(1.25rem,env(safe-area-inset-bottom))] lg:static lg:bg-none">
          {note && <p className="m-0 text-center text-base leading-snug font-semibold text-signal" role="status">{note}</p>}
          {standing === 'refused'
            ? <button className={yellowButton} onClick={onStartOver} type="button">Fazer outro cadastro</button>
            : <button aria-busy={busy} className={cn(yellowButton, 'relative overflow-hidden')} disabled={busy} onClick={() => void press()} type="button">
              {/* let in: a light passes over the way in, from time to time */}
              {standing === 'approved' && <span aria-hidden="true" className="pointer-events-none absolute inset-y-0 left-0 hidden w-1/4 bg-linear-to-r from-transparent via-white/60 to-transparent motion-safe:block motion-safe:animate-shine" />}
              {standing === 'approved' ? <><LogIn aria-hidden="true" />{busy ? 'Entrando…' : password ? 'Entrar agora' : 'Ir para o login'}</> : busy ? 'Conferindo…' : 'Entrar quando liberar'}
            </button>}
          <button className={quietOnGreen} onClick={onAnother} type="button">Cadastrar outra pessoa neste aparelho</button>
          {shared && left <= 20 && <p className="m-0 text-center text-base text-moss-102" role="status">Esta tela volta ao início em {Math.max(0, left)} s.</p>}
        </div>
      </div>
    </div>
  );
}
