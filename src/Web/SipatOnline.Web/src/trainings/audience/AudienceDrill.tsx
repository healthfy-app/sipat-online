import { useCallback } from 'react';
import { listAudiencePeople, type AudienceTarget, type PartAsked, type RegistryPerson } from '@/api';
import { sectorColumn, unitColumn, whoColumn } from '@/collaborators/person/personColumns';
import { personKind, personStep } from '@/collaborators/person/personStep';
import { personView } from '@/collaborators/person/personView';
import { DrillPanel, type DrillView } from '@/drill/DrillPanel';
import type { RecordColumn } from '@/drill/RecordTable';
import { ServerRecordList } from '@/drill/ServerRecordList';
import type { Drill } from '@/drill/useDrill';
import { leftOutStep, receivingStep } from './audienceSteps';

const columns: readonly RecordColumn<RegistryPerson, 'name' | 'unit' | 'sector'>[] = [whoColumn(), unitColumn, sectorColumn];

/** Who is behind the numbers of an audience, saved or only being chosen, and of each person the training to the last video. */
export default function AudienceDrill({ drill, targets }: { drill: Drill; targets: readonly AudienceTarget[] }) {
  const people = (label: string, leftOut: boolean) => <AudiencePeople label={label} leftOut={leftOut} onOpen={id => drill.open(personStep(id))} targets={targets} />;
  const views = {
    [receivingStep.kind]: (): DrillView => ({ title: 'Quem vai receber', body: people('Quem vai receber', false) }),
    [leftOutStep.kind]: (): DrillView => ({ title: 'Sem unidade ou setor', description: 'Têm acesso e não vão receber', body: people('Sem unidade ou setor', true) }),
    [personKind]: (about: string) => personView(about),
  };
  return <DrillPanel drill={drill} views={views} />;
}

function AudiencePeople({ targets, leftOut, label, onOpen }: { targets: readonly AudienceTarget[]; leftOut: boolean; label: string; onOpen: (personId: string) => void }) {
  // the groups are the same until another is marked, however often the page above is drawn
  const groups = JSON.stringify(targets);
  const read = useCallback((part: PartAsked) => listAudiencePeople(JSON.parse(groups) as AudienceTarget[], leftOut, part), [groups, leftOut]);
  return <ServerRecordList columns={columns} empty="Ninguém está aqui agora." find="Buscar por nome ou login" label={label} onOpen={person => onOpen(person.id)} read={read} start="name" />;
}
