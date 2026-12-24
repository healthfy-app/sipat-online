import { useEffect, useRef } from 'react';
import type { TenantBranding } from '@/api';
import { cn } from '@/lib/utils';
import { Cracha } from './badge/Cracha';
import type { Draft, Sent } from './draft';
import { typeface } from './look';
import { Floor } from './SignupStage';
import { useSharedDeviceTimeout } from './useSharedDeviceTimeout';
import { useSignupStanding } from './useSignupStanding';
import { WaitingActions } from './desk/WaitingActions';
import { WaitingWords } from './desk/WaitingWords';

export default function WaitingScreen({ sent, draft, tenant, password, atLogin, onEnter, onAnother, onStartOver }: {
  sent: Sent; draft: Draft; tenant: TenantBranding; password: boolean;
  /** Asked without a link, from the login page. */
  atLogin: boolean;
  onEnter: (login: string) => Promise<void>; onAnother: () => void; onStartOver: () => void;
}) {
  const { answer, standing, ask } = useSignupStanding(sent.receipt, onStartOver);
  const { shared, left } = useSharedDeviceTimeout(onAnother);
  const name = answer?.name ?? sent.name;
  const login = answer?.login ?? sent.login;
  const place = [answer?.sector ?? sent.sector, answer?.unit ?? sent.unit].filter(Boolean).join(' · ');
  const head = useRef<HTMLHeadingElement>(null);
  useEffect(() => { window.scrollTo(0, 0); head.current?.focus({ preventScroll: true }); }, [standing]);

  return (
    <div className={cn('relative isolate z-[21] -mt-1 flex min-h-dvh flex-col overflow-clip bg-forest text-white lg:bg-[radial-gradient(80%_110%_at_50%_0%,var(--color-fern-627)_0%,var(--color-forest)_48%,var(--color-forest-deep)_100%)]', typeface)} id="app-content" tabIndex={-1}>
      <Floor />
      <div className="mx-auto flex w-full max-w-md flex-1 flex-col px-5">
        <Cracha className="origin-top motion-safe:animate-hang" sways={standing === 'pending'} company={tenant.tenantName} login={standing === 'refused' ? null : login || null} logo={tenant.logoReference} name={name}
          picture={draft.picture} place={place} state={standing} />
        <WaitingWords atLogin={atLogin} headRef={head} login={login} name={name} standing={standing} />
        {/* on a short screen the badge goes by under the button, which stays in sight */}
        <div className="sticky bottom-0 z-20 -mx-5 mt-auto grid gap-2 bg-[linear-gradient(to_top,var(--color-forest)_calc(100%-1.5rem),--alpha(var(--color-forest)/0%))] px-5 pt-7 pb-[max(1.25rem,env(safe-area-inset-bottom))] lg:static lg:bg-none">
          <WaitingActions answer={answer} ask={ask} onAnother={onAnother} onEnter={onEnter} onStartOver={onStartOver} password={password} sentLogin={sent.login} standing={standing} />
          {shared && left <= 20 && <p className="m-0 text-center text-base text-moss-102" role="status">Esta tela volta ao início em {Math.max(0, left)} s.</p>}
        </div>
      </div>
    </div>
  );
}
