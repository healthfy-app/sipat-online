import { Check, TriangleAlert, X } from 'lucide-react';
import { useEffect, useRef, useState } from 'react';
import type { SignupWaiting } from '@/api';
import { Button } from '@/components/ui/button';
import { Dialog } from '@/components/ui/dialog';
import { cn } from '@/lib/utils';
import { cardTheme } from '@/signup/badge/cardColors';
import { Cracha } from '@/signup/badge/Cracha';
import { typeface } from '@/signup/look';
import { ago, alertText } from '@/signup/signupText';
import { plate } from '@/signup/badge/textures';

/** The badge of someone who waits, hanging as on their own phone: let in from here, it takes its seal before it goes. */
export default function BadgeDialog({ person, company, logo, color, onApprove, onRefuse, onClose }: {
  person: SignupWaiting; company: string; logo: string | null; color: string | null; onApprove: () => Promise<boolean | null>; onRefuse: () => Promise<boolean | null>; onClose: () => void;
}) {
  const [state, setState] = useState<'pending' | 'approved'>('pending');
  const [busy, setBusy] = useState(false);
  const asked = `Pediu ${ago(person.createdAt)}, ${person.atLogin ? 'pela tela de login' : `pelo link ${person.link}`}.`;
  const close = useRef(onClose);
  close.current = onClose;
  useEffect(() => {
    if (state !== 'approved') return;
    const timer = window.setTimeout(() => close.current(), 2000);
    return () => window.clearTimeout(timer);
  }, [state]);
  // null: thought better of it, and the badge stays; refused by the server: what it said is on the page behind
  const act = async (work: () => Promise<boolean | null>, seal: boolean) => {
    setBusy(true);
    const done = await work();
    setBusy(false);
    if (done === true && seal) setState('approved');
    else if (done !== null) close.current();
  };
  return <Dialog busy={busy} className={cn('grid-rows-[minmax(0,1fr)] bg-forest text-white [&>div]:p-0', '[&>header]:absolute [&>header]:top-0 [&>header]:right-0 [&>header]:z-30 [&>header]:border-0 [&>header>div]:sr-only',
    '[&>header>button]:text-white/75 [&>header>button]:hover:bg-white/10 [&>header>button]:hover:text-white', typeface)}
    description={asked} named onClose={onClose} size="sm" title={person.name}>
    <div className="relative isolate grid justify-items-center gap-5 overflow-clip px-5 pb-6" style={cardTheme(color)}>
      <span aria-hidden="true" className="absolute inset-0 -z-10 bg-[radial-gradient(90%_60%_at_50%_-8%,--alpha(var(--color-mint)/20%),transparent_70%)]" />
      <span aria-hidden="true" className="absolute inset-0 -z-10 opacity-[0.07]" style={plate} />
      <Cracha className="origin-top motion-safe:animate-hang" company={company} login={person.login} logo={logo} name={person.name} picture={person.picture}
        place={[person.sector, person.unit].filter(Boolean).join(' · ')} state={state} />
      <div className="grid w-full max-w-74 gap-3">
        {person.alerts.length > 0 && state === 'pending' && <ul aria-label="Alertas" className="m-0 grid list-none gap-1.5 p-0">
          {person.alerts.map(alert => <li className="flex items-start gap-2 rounded-lg bg-signal-soft px-3 py-2 text-sm leading-snug font-semibold text-signal-ink" key={alert}><TriangleAlert aria-hidden="true" className="mt-px size-4 shrink-0" />{alertText(alert, person)}</li>)}
        </ul>}
        <p aria-live="polite" className="m-0 text-center text-sm text-white/80">{state === 'approved' ? `${person.name.split(' ')[0]} já pode entrar.` : asked}</p>
        <div className={cn('grid grid-cols-2 gap-2', state === 'approved' && 'invisible')}>
          <Button className="bg-signal text-forest-deep hover:bg-gold-94" disabled={busy} onClick={() => void act(onApprove, true)} size="lg"><Check aria-hidden="true" />Liberar</Button>
          <Button className="border-white/30 bg-transparent text-white hover:border-white/50 hover:bg-white/10 hover:text-white" disabled={busy} onClick={() => void act(onRefuse, false)} size="lg" variant="outline"><X aria-hidden="true" />Recusar</Button>
        </div>
      </div>
    </div>
  </Dialog>;
}
