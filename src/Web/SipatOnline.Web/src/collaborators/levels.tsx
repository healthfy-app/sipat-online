import type { AccountPower, CompanyLevel } from '@/api';
import { Badge } from '@/components/ui/badge';

export const levelName: Record<CompanyLevel, string> = {
  Collaborator: 'Colaborador', Coordinator: 'Coordenador', Administrator: 'Administrador', Operation: 'SIPAT Online',
};

/** The badge of who takes care of something. A collaborator like any other has none: it is what everyone is. */
export function LevelBadge({ level }: { level?: CompanyLevel | null }) {
  if (level !== 'Administrator' && level !== 'Coordinator') return null;
  return <Badge variant={level === 'Administrator' ? 'solid' : 'default'}>{levelName[level]}</Badge>;
}

const powers: AccountPower[] = ['None', 'See', 'Record', 'Account'];

/** Whether whoever is signed in may do this about the account: a button that would be refused is not shown. */
export const may = (account: { power?: AccountPower | null }, need: AccountPower): boolean =>
  account.power == null || powers.indexOf(account.power) >= powers.indexOf(need);
