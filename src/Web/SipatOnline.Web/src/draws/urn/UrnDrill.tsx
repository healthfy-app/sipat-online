import type { DrawChosen } from '@/api';
import { personKind, personStep } from '@/collaborators/person/personStep';
import { personView } from '@/collaborators/person/personView';
import { DrillPanel, type DrillView } from '@/drill/DrillPanel';
import type { Drill } from '@/drill/useDrill';
import { StartedUrn, UrnAhead } from './UrnPeople';
import { urnAheadStep, urnKind } from './urnSteps';

/**
 * Who is behind the numbers of a draw and, of each person, the training to the last video. `chosen`: the draw that is only
 * being chosen, in the window that makes it.
 */
export default function UrnDrill({ drill, chosen }: { drill: Drill; chosen?: DrawChosen }) {
  const toPerson = (personId: string) => drill.open(personStep(personId));

  const ofDraw = (about: string): DrillView => {
    const [drawId, round] = about.split('_');
    return round === undefined
      ? { title: 'Na urna', description: 'Como ela ficou fechada no começo do sorteio', body: <StartedUrn drawId={drawId} label="Na urna" onOpen={toPerson} round={null} /> }
      : { title: 'Ainda na urna', description: 'Quem pode ser sorteado nesta rodada', body: <StartedUrn drawId={drawId} label="Ainda na urna" onOpen={toPerson} round={Number(round)} /> };
  };
  const ofChosen = (): DrillView | null => chosen
    ? { title: 'Na urna hoje', description: 'Quem já cumpre a regra, se o sorteio fosse agora', body: <UrnAhead chosen={chosen} label="Na urna hoje" onOpen={toPerson} /> }
    : null;

  return <DrillPanel drill={drill} views={{ [urnKind]: ofDraw, [urnAheadStep.kind]: ofChosen, [personKind]: about => personView(about) }} />;
}
