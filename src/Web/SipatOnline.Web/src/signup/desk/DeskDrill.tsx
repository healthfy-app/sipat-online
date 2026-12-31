import type { SignupLink } from '@/api';
import { personStep } from '@/collaborators/person/personStep';
import { DrillPanel } from '@/drill/DrillPanel';
import type { DrillStep } from '@/drill/drillSteps';
import type { Drill } from '@/drill/useDrill';
import { placeViews } from '@/registry/people/placeViews';
import { LinkPeople } from './LinkPeople';

const placesKind = 'vagas';
/** The step to who took the places of a link. */
export const placesStep = (linkId: string): DrillStep => ({ kind: placesKind, about: linkId });

/** What is behind the numbers of the signup that are not a column of the desk: who has access, and who took the places of a link. */
export function DeskDrill({ drill, links }: { drill: Drill; links: readonly SignupLink[] }) {
  const placesOf = (linkId: string) => {
    const link = links.find(item => item.id === linkId);
    return link ? { title: link.name, named: true, description: 'Quem usou as vagas', body: <LinkPeople linkId={linkId} onOpen={id => drill.open(personStep(id))} /> } : null;
  };
  return <DrillPanel drill={drill} views={{ ...placeViews(drill), [placesKind]: placesOf }} />;
}
