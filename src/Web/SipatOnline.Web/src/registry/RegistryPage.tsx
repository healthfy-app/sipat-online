import { useState } from 'react';
import {
  addRegistryItems, addUnitSectors, removeRegistryItem, removeUnitSector, updateRegistryItem,
  type CompanyRegistry, type RegistryItem, type RegistryKind,
} from '@/api';
import { Page, PageHeader } from '@/components/ui/page';
import DelegateDialog from '@/coordination/DelegateDialog';
import LoadingState from '@/components/LoadingState';
import { useUnitScope } from '@/trainings/audience/unitScope';
import RegistryList from './RegistryList';
import UnitTree from './UnitTree';
import { placeStep } from './people/placeStep';
import { placeViews } from './people/placeViews';
import { companyRegistry } from '@/collaborators/companyPeople';
import { DoneNote, ErrorNote } from '@/components/ui/note';
import { DrillPanel } from '@/drill/DrillPanel';
import { useDrill } from '@/drill/useDrill';
import { useLoaded } from '@/lib/useLoaded';

/**
 * How the company is organized: its units, each with its sectors inside; the names of the sectors, which are the same
 * across the units. No participant field is required: who has a registration, an e-mail or a sector keeps it, and who has
 * not is not held back. Each unit says who coordinates it, and it is chosen right there. A coordinator has here the
 * sectors of their units, and nothing of the company's lists.
 */
export default function RegistryPage() {
  const { mine } = useUnitScope();
  const { answer: registry, setAnswer: setRegistry, down, load } = useLoaded<CompanyRegistry>(companyRegistry);
  const [notice, setNotice] = useState('');
  const [delegating, setDelegating] = useState<RegistryItem | null>(null);
  const drill = useDrill();

  const remove = async (kind: RegistryKind, item: RegistryItem) => {
    const { deleted } = await removeRegistryItem(kind, item.id);
    setNotice(deleted ? `${item.name} foi excluído.` : `${item.name} está em uso: foi desativado e não aparece mais nas listas.`);
    await load();
  };

  const replaceItem = (kind: RegistryKind, updated: RegistryItem) => setRegistry(current => current && {
    ...current, [kind]: current[kind].map(item => item.id === updated.id ? updated : item),
  });

  return <Page>
    <PageHeader
      description={mine ? 'Os setores da unidade que você coordena.' : 'As unidades da empresa e os setores de cada uma.'}
      eyebrow={mine ? 'Gestão da unidade' : 'Gestão da empresa'}
      title={mine ? 'Setores' : 'Cadastro'}
    />
    <ErrorNote>{down}</ErrorNote>
    <DoneNote>{notice}</DoneNote>
    {!registry ? (down ? null : <LoadingState>Carregando o cadastro...</LoadingState>) : <>
      <UnitTree
        onAddSectors={async (unit, names) => setRegistry(await addUnitSectors(unit.id, names))}
        onAddUnits={mine ? undefined : async names => setRegistry(await addRegistryItems('units', names))}
        onChangeUnit={mine ? undefined : async (unit, change) => replaceItem('units', await updateRegistryItem('units', unit.id, change))}
        onDelegate={mine ? undefined : setDelegating}
        onPeople={place => drill.open(placeStep(place))}
        onRemoveUnit={mine ? undefined : unit => remove('units', unit)}
        onRemoveSector={async (unit, sector) => setRegistry(await removeUnitSector(unit.id, sector.id))}
        registry={registry}
      />
      {!mine && registry.sectors.length > 0 && <RegistryList
        description="Os nomes dos setores valem para a empresa toda: o RH de Minas e o RH de São Paulo são o mesmo setor, em duas unidades. Renomear aqui muda em todas."
        idPrefix="sectors" items={registry.sectors} title="Nomes dos setores"
        onChange={async (item, change) => replaceItem('sectors', await updateRegistryItem('sectors', item.id, change))}
        onPeople={sector => drill.open(placeStep({ sectorId: sector.id }))}
        onRemove={item => remove('sectors', item)}
      />}
      <DrillPanel drill={drill} views={placeViews(drill, registry)} />
    </>}
    {delegating && <DelegateDialog onClose={() => setDelegating(null)} onDone={async message => { setDelegating(null); setNotice(message); await load(); }} unit={delegating} />}
  </Page>;
}
