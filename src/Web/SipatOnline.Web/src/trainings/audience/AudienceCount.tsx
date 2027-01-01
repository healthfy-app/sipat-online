import type { AudienceTarget } from '@/api';
import { DrillNumber, DrillText } from '@/drill/DrillNumber';
import { useHeldDrill } from '@/drill/useHeldDrill';
import { plural } from '@/lib/format';
import AudienceDrill from './AudienceDrill';
import { leftOutStep, receivingStep } from './audienceSteps';

/** How many people receive it, and who they are, or what is still missing to say it. */
export default function AudienceCount({ mode, said, count }: {
  mode: 'company' | 'choose' | null; said: AudienceTarget[] | null; count: { receiving: number; leftOutUnplaced: number } | null;
}) {
  const drill = useHeldDrill();
  if (mode === null || said === null) return (
    <p aria-live="polite" className="m-0 min-h-5 text-sm text-muted-foreground">{mode === null ? 'Escolha para quem é o treinamento.' : 'Marque pelo menos uma unidade ou um setor.'}</p>
  );
  return <>
    <p aria-live="polite" className="m-0 min-h-5 text-sm">
      {count && <>
        <strong><DrillNumber onOpen={() => drill.open(receivingStep)} value={count.receiving}>{plural(count.receiving, 'pessoa vai receber', 'pessoas vão receber')}</DrillNumber></strong>
        {count.leftOutUnplaced > 0 && <span className="text-muted-foreground"> · <DrillText onOpen={() => drill.open(leftOutStep)}>
          {plural(count.leftOutUnplaced, 'pessoa sem unidade ou setor não vai receber', 'pessoas sem unidade ou setor não vão receber')}</DrillText></span>}
      </>}
    </p>
    <AudienceDrill drill={drill} targets={said} />
  </>;
}
