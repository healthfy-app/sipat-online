import type { CompanyRegistry, ParticipantAccount } from '@/api';
import { Stat } from '@/components/ui/page';
import { whole } from '@/lib/format';
import type { ListFilter } from './collaboratorsLists';

/** The numbers of who is on screen, each the way to them in the list below. With a training chosen (`ofTraining`), of who receives it. */
export function CollaboratorsSummary({ counts, ofTraining, registry, people, showing, onShow }: {
  counts: { total: number; active: number; receiving: number; completed: number; running: number };
  ofTraining: boolean; registry: CompanyRegistry | null; people: ParticipantAccount[];
  /** Which of the numbers the list is showing the people of; null when it is of none. */
  showing: ListFilter | null; onShow: (filter: ListFilter) => void;
}) {
  const of = (filter: ListFilter, count: number) => ({ value: whole(count), pressed: showing === filter, onClick: count > 0 ? () => onShow(filter) : undefined });
  return <section aria-label="Resumo dos colaboradores" className="grid grid-cols-[repeat(auto-fit,minmax(min(100%,11rem),1fr))] gap-3 max-[720px]:grid-cols-2">
    <Stat className="content-start" label={ofTraining ? 'Recebem' : 'Colaboradores'} {...of('all', ofTraining ? counts.receiving : counts.total)} />
    <Stat className="content-start" hint={registry?.maxPeople ? `${whole(registry.people ?? people.filter(person => person.isActive).length)} de ${whole(registry.maxPeople)} acessos contratados em uso` : undefined}
      label="Com acesso ativo" {...of('active', counts.active)} />
    <Stat className="content-start" label="Em andamento" {...of('in-progress', counts.running)} />
    <Stat className="content-start" label="Concluíram" {...of('completed', counts.completed)} />
  </section>;
}
