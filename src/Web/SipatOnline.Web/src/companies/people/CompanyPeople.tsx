import { useCallback } from 'react';
import { listCompanyPeople, type PartAsked } from '@/api';
import { progressColumn, unitColumn, whoColumn } from '@/collaborators/person/personColumns';
import { ServerRecordList } from '@/drill/ServerRecordList';

const columns = [whoColumn(), unitColumn, progressColumn];

/** Who has access in a company, whoever went furthest first, for the operation. */
export function CompanyPeople({ companyId, onOpen }: { companyId: string; onOpen: (personId: string) => void }) {
  const read = useCallback(async (part: PartAsked) => {
    const { items, totalCount } = await listCompanyPeople(companyId, part);
    return { totalCount, items: items.map(person => ({ ...person, person: person.displayName, login: person.loginIdentifier, unit: person.unitName ?? null })) };
  }, [companyId]);
  return <ServerRecordList columns={columns} empty="Ninguém com acesso ativo." find="Buscar por nome ou login" label="Participantes" onOpen={person => onOpen(person.id)} read={read} start="progress" />;
}
