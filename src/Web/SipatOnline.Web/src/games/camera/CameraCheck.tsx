import { useState } from 'react';
import { Check, Pointer, RotateCcw } from 'lucide-react';
import { cn } from '@/lib/utils';
import { stageButton } from '../stageLooks';
import { CameraAbout } from './CameraAbout';
import type { CameraUse } from './cameraUses';
import { GestureDrawing } from './GestureDrawing';
import { HoldRing } from './HoldRing';
import { Mirror } from './Mirror';
import type { CameraSession } from './readings';
import { useCameraCheck } from './useCameraCheck';

/** What went wrong, and whether trying again can help. */
const troubles = {
  denied: { said: 'A câmera está bloqueada para este site. Toque no ícone ao lado do endereço, libere a câmera e tente de novo.', again: true },
  busy: { said: 'Outro aplicativo está usando a câmera. Feche e tente de novo.', again: true },
  failed: { said: 'A câmera não abriu desta vez.', again: true },
  missing: { said: 'Não encontramos uma câmera neste aparelho.', again: false },
  slow: { said: 'Este aparelho demora para acompanhar a câmera.', again: false },
};

interface CameraCheckProps {
  use: CameraUse; /** Who has just played with it only needs to be seen, not to learn the gestures again. */ practised: boolean;
  onReady: (camera: CameraSession) => void; onWithout: () => void;
}

/**
 * Between "play with the camera" and the game: says how it is played and what happens to the picture, and only then
 * asks for the permission, brings what it needs and has the person try the gesture once, before anything counts.
 * Playing by touch is one tap away the whole time.
 */
export function CameraCheck(props: CameraCheckProps) {
  const [told, setTold] = useState(props.practised);
  return told ? <CameraTrial {...props} /> : <CameraAbout onGo={() => setTold(true)} onWithout={props.onWithout} use={props.use} />;
}

function CameraTrial({ use, practised, onReady, onWithout }: CameraCheckProps) {
  const { camera, stage, trouble, share, step, fill, retry } = useCameraCheck(use, practised, onReady);
  const without = (look: string) => <button className={look} onClick={onWithout} type="button"><Pointer aria-hidden="true" className="size-5" />Jogar sem a câmera</button>;

  if (trouble) return <div className="my-auto grid justify-items-center gap-5 px-5 pt-4 pb-8 text-center" role="alert">
    <p className="m-0 max-w-md font-display text-xl leading-snug font-bold text-balance">{troubles[trouble].said}</p>
    <p className="m-0 max-w-md text-base leading-snug text-white/80">Dá para jogar tocando na tela, e os pontos são os mesmos.</p>
    <div className="flex flex-wrap justify-center gap-3">
      {without(stageButton.gold)}
      {troubles[trouble].again && <button className={stageButton.quiet} onClick={retry} type="button"><RotateCcw aria-hidden="true" className="size-5" />Tentar de novo</button>}
    </div>
  </div>;

  return <div className="my-auto grid justify-items-center gap-4 px-4 pt-1 pb-6 text-center">
    <div className="relative aspect-square max-h-[calc(100dvh-20rem)] min-h-56 w-full max-w-md overflow-hidden rounded-3xl bg-black/25 ring-1 ring-white/15 ring-inset @lg:aspect-4/3">
      {camera && <Mirror camera={camera} notice="middle" shade="bg-linear-to-t from-forest-deep/45 to-transparent to-40%" />}
      {stage === 'asking' && <p className="absolute inset-0 m-0 grid place-items-center px-8 text-lg leading-snug font-semibold text-white/90">Toque em Permitir quando o navegador pedir a câmera.</p>}
      {stage === 'loading' && <div className="absolute inset-0 grid place-content-center gap-3 px-10">
        <p className="m-0 text-lg font-semibold">Preparando a câmera…</p>
        <span aria-label="Quanto já baixou" aria-valuemax={100} aria-valuemin={0} aria-valuenow={Math.round(share * 100)} className="block h-2 w-56 max-w-full overflow-hidden rounded-full bg-white/20" role="progressbar">
          <span className="block h-full rounded-full bg-signal transition-[width] duration-200" style={{ width: `${Math.max(4, share * 100)}%` }} />
        </span>
        <p className="m-0 text-sm text-white/75">Só demora na primeira vez.</p>
      </div>}
      {/* what is asked for, drawn: the gesture is copied from it */}
      {stage === 'trying' && <GestureDrawing className="absolute top-3 left-3 h-20 rounded-2xl bg-forest-deep/80 p-2.5 text-white" shows={step.shows} />}
      {camera && <HoldRing className={cn('absolute right-4 bottom-4 size-16', stage === 'ready' && 'bg-signal text-forest-deep')} fill={fill}>
        {stage === 'ready' && <Check className="size-8" strokeWidth={3} />}
      </HoldRing>}
    </div>
    <div aria-live="polite" className="grid min-h-16 gap-1">
      {camera && <p className="m-0 font-display text-2xl leading-tight font-bold text-balance">{stage === 'ready' ? 'Isso! Vamos lá.' : step.title}</p>}
      {stage === 'trying' && <p className="m-0 text-base leading-snug text-balance text-white/80">{step.tip}</p>}
      {!camera && <p className="m-0 text-base leading-snug text-white/80">A imagem não sai do seu aparelho: ninguém vê e nada é gravado.</p>}
    </div>
    {without(stageButton.quiet)}
  </div>;
}
