import { MotionConfig } from 'motion/react';
import { RefreshCw } from 'lucide-react';
import { useState, type MouseEvent } from 'react';
import { useLocation, useNavigate } from 'react-router-dom';
import type { Look } from '@/learning/buddy/traits/fields';
import { ActionButton, Stage } from '@/ranking/Stage';
import { LeaveDialog } from './LeaveDialog';
import { ReadyOnes } from './ReadyOnes';
import { useAvatar } from './useAvatar';
import { Workshop } from './Workshop';

/**
 * Where a person makes the character that stands for them in the games ranking: on the same stage as the ranking, in the
 * company's colours. It is for who hardly uses a computer: they touch the one already made that looks most like them, and
 * it is theirs; then they change what they want, one thing at a time. It is kept on their account, so it is the same on
 * any phone or computer.
 */
export default function AvatarEditorPage({ tenantName, tenantLogo, brandColor, live3d = false }: {
  tenantName: string; tenantLogo?: string | null; brandColor?: string | null;
  /** The company has the 3D character on: it moves. */
  live3d?: boolean;
}) {
  const from = (useLocation().state as { from?: string } | null)?.from;
  const back = from === '/perfil' ? { to: '/perfil', label: 'Meu perfil' } : { to: '/learning/ranking', label: 'Ranking dos jogos' };
  const go = useNavigate();
  const avatar = useAvatar();
  const { opened, failure, none, look, changed, busy, change, retry, save } = avatar;
  // who has a character sees the ones already made again only when they ask for them
  const [swapping, setSwapping] = useState(false);
  const [leaving, setLeaving] = useState(false);

  const show = (ready: boolean) => { setSwapping(ready); window.scrollTo(0, 0); };
  const pick = (next: Look) => { change(next); show(false); };
  const leave = (event: MouseEvent) => {
    if (!changed) return;
    event.preventDefault();
    setLeaving(true);
  };
  const saveAndLeave = async () => { if (await save()) void go(back.to); else setLeaving(false); };

  return <MotionConfig reducedMotion="user">
    <Stage back={{ ...back, onClick: leave }} brandColor={brandColor} pinned tenantLogo={tenantLogo} tenantName={tenantName}>
      {failure && <div className="mt-6 grid justify-items-start gap-3 rounded-3xl bg-white/8 p-5 ring-1 ring-white/14 ring-inset" role="alert">
        <p className="m-0 text-base text-white/85">Não foi possível abrir o seu avatar. {failure}</p>
        <ActionButton onClick={retry}><RefreshCw aria-hidden="true" className="size-4" />Tentar de novo</ActionButton>
      </div>}
      {opened && (none || swapping
        ? <ReadyOnes mine={none ? null : look} onBack={() => show(false)} onPick={pick} tenantName={tenantName} />
        : <Workshop avatar={avatar} brandColor={brandColor} live3d={live3d} onSwap={() => show(true)} />)}
    </Stage>
    {leaving && <LeaveDialog busy={busy} onClose={() => setLeaving(false)} onLeave={() => void go(back.to)} onSave={() => void saveAndLeave()} />}
  </MotionConfig>;
}
