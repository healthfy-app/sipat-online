import { ArrowLeft } from 'lucide-react';
import { useCallback } from 'react';
import { Link, useParams } from 'react-router-dom';
import type { DrawLive } from '@/api';
import { Stage } from '@/ranking/Stage';
import DrawStage from './DrawStage';
import { markDrawShown } from '@/draws/mine/useMyDraws';

/**
 * A draw's own page in the participant's area, on the company's stage like the ranking: the countdown by the server's
 * clock, the draw at its hour and who won, the same as on every other screen. Once it showed the winners, the result
 * no longer opens by itself on the trainings' page.
 */
export default function DrawLivePage({ tenantName, tenantLogo, brandColor }: { tenantName: string; tenantLogo?: string | null; brandColor?: string | null }) {
  const { drawId = '' } = useParams<{ drawId: string }>();
  const shown = useCallback((live: DrawLive) => markDrawShown(live.id), []);
  return <Stage back={{ to: '/learning', label: 'Meus treinamentos' }} brandColor={brandColor} tenantLogo={tenantLogo} tenantName={tenantName}>
    <DrawStage id={drawId} key={drawId} onResult={shown} source="learner"
      gone={<Link className="mt-2 inline-flex min-h-11 items-center gap-2 rounded-full bg-white px-5 font-display text-[0.9375rem] font-bold text-(--rank-ink) no-underline transition-transform duration-150 active:scale-[0.97] focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-(--rank-tint)" to="/learning">
        <ArrowLeft aria-hidden="true" className="size-4" />Voltar aos meus treinamentos
      </Link>} />
  </Stage>;
}
