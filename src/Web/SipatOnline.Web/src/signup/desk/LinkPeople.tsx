import { useCallback } from 'react';
import { listSignupLinkPeople, type PartAsked, type SignupLinkPerson } from '@/api';
import { whoColumn } from '@/collaborators/person/personColumns';
import { whenColumn } from '@/drill/recordColumns';
import type { RecordColumn } from '@/drill/RecordTable';
import { ServerRecordList } from '@/drill/ServerRecordList';

const columns: RecordColumn<SignupLinkPerson, 'name' | 'waiting' | 'signedUpAt'>[] = [
  whoColumn(),
  { key: 'waiting', label: 'Situação', by: person => (person.waiting ? 1 : 0), show: person => (person.waiting ? 'Esperando' : 'Já entrou'), first: 'descending' },
  whenColumn('signedUpAt', 'Quando', person => person.signedUpAt),
];

/** Who took the places of a link, the last ones first: in already, or waiting to be let in. */
export function LinkPeople({ linkId, onOpen }: { linkId: string; onOpen: (personId: string) => void }) {
  const read = useCallback((part: PartAsked) => listSignupLinkPeople(linkId, part), [linkId]);
  return <ServerRecordList columns={columns} empty="Ninguém se cadastrou por este link ainda." find="Buscar por nome ou login" label="Quem usou as vagas"
    onOpen={({ personId }) => { if (personId) onOpen(personId); }} opens={person => person.personId !== null && person.person !== null} read={read} start="signedUpAt" />;
}
