import type { CompanyRegistry, ParticipantAccount } from '@/api';
import { Stat } from '@/components/ui/page';

/** The numbers of who is on screen. With a training chosen (`ofTraining`), of who receives it. */
export function CollaboratorsSummary({ counts, ofTraining, registry, people }: {
  counts: { total: number; active: number; receiving: number; completed: number; running: number };
  ofTraining: boolean; registry: CompanyRegistry | null; people: ParticipantAccount[];
}) {
  return <section aria-label="Resumo dos colaboradores" className="grid grid-cols-[repeat(auto-fit,minmax(min(100%,11rem),1fr))] gap-3 max-[720px]:grid-cols-2">
    {ofTraining ? <Stat label="Recebem" value={counts.receiving} /> : <Stat label="Colaboradores" value={counts.total} />}
    <Stat hint={registry?.maxPeople ? `${(registry.people ?? people.filter(person => person.isActive).length).toLocaleString('pt-BR')} de ${registry.maxPeople.toLocaleString('pt-BR')} acessos contratados em uso` : undefined}
      label="Com acesso ativo" value={counts.active} />
    <Stat label="Em andamento" value={counts.running} />
    <Stat label="Concluíram" value={counts.completed} />
  </section>;
}
