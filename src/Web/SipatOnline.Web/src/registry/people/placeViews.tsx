import { personKind, personStep } from '@/collaborators/person/personStep';
import { personView } from '@/collaborators/person/personView';
import type { DrillView, DrillViews } from '@/drill/DrillPanel';
import type { Drill } from '@/drill/useDrill';
import { PlacePeople } from './PlacePeople';
import { placeAbout, placeKind } from './placeStep';

type Named = readonly { id: string; name: string }[];

/**
 * What a page that counts people by where they are shows on its panel: who is in a place and, of each one, the training
 * to the last video. `units` and `sectors` are the ones the page has: another one has nothing to show.
 */
export function placeViews(drill: Drill, { units = [], sectors = [] }: { units?: Named; sectors?: Named } = {}): DrillViews {
  const ofPlace = (about: string): DrillView | null => {
    const place = placeAbout(about);
    const asked = [[place.sectorId, sectors], [place.unitId, units]] as const;
    const names = asked.filter(([id]) => id).map(([id, all]) => all.find(item => item.id === id)?.name);
    if (names.includes(undefined)) return null;
    const title = names.length > 0 ? names.join(' · ') : 'Com acesso ativo';
    return {
      title, named: names.length > 0, description: names.length > 0 ? 'Com acesso ativo' : undefined,
      body: <PlacePeople label={title} onOpen={id => drill.open(personStep(id))} place={place} />,
    };
  };
  return { [placeKind]: ofPlace, [personKind]: about => personView(about) };
}
