import { pluralize } from '@/courseEditor/courseFormat';
import { siteLanguage } from '@/i18n/language';
import type { TeamUnit } from '@/api';

/** Who it is about. */
export interface DelegatePerson { id: string; name: string; unitId: string | null }

export interface Outcome {
  /** Something was given or taken: the message for the page, which reads its people again. */
  onDone: (message: string) => void | Promise<void>;
  onClose: () => void;
}

/** "Vila Velha, Serra e Cariacica". */
export const inWords = (names: string[]): string => new Intl.ListFormat(siteLanguage()).format(names);

export const afterwards = 'Se a pessoa já estiver com a plataforma aberta, a gestão aparece ao atualizar a página ou em até 5 minutos.';
export const peopleOf = (unit: TeamUnit) => pluralize(unit.people, 'pessoa', 'pessoas');
export const toggled = (set: ReadonlySet<string>, id: string) => { const next = new Set(set); if (!next.delete(id)) next.add(id); return next; };
