import { useCallback } from 'react';
import { whoColumn } from '@/collaborators/person/personColumns';
import { Arriving } from '@/drill/Arriving';
import { RecordList } from '@/drill/RecordList';
import type { RecordColumn } from '@/drill/RecordTable';
import { useLoaded } from '@/lib/useLoaded';
import { listPartnerManagers } from '../api';

interface Manager { id: string; person: string; login: string; email: string | null }

const words = (manager: Manager) => [manager.person, manager.login, manager.email];
const columns: RecordColumn<Manager, 'name' | 'email'>[] = [
  { ...whoColumn(), label: 'Gestor' },
  { key: 'email', label: 'E-mail', by: manager => manager.email, show: manager => <span className="[overflow-wrap:anywhere]" data-no-translate>{manager.email}</span> },
];

/** Who signs in at a partner's address and takes care of its companies. */
export function PartnerManagers({ partnerId }: { partnerId: string }) {
  const { answer, down, load } = useLoaded(useCallback(
    async () => (await listPartnerManagers(partnerId)).map(({ name, login, email }): Manager => ({ id: login, person: name, login, email })), [partnerId]));
  if (!answer) return <Arriving down={down} load={load}>Carregando os gestores...</Arriving>;
  return <RecordList columns={columns} empty="Ninguém com acesso ativo." find="Buscar por nome ou login" label="Gestores" rows={answer} start="name" words={words} />;
}
