import { TriangleAlert } from 'lucide-react';
import { Link } from 'react-router-dom';
import type { TeamUnit } from '@/api';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { EmptyState } from '@/components/ui/page';
import { pluralize } from '@/courseEditor/courseFormat';
import { DrillNumber } from '@/drill/DrillNumber';
import { Avatar } from '@/profile/Avatar';
import type { DelegatePerson } from './delegation';
import { TeamSection, teamList } from './TeamSection';

/** Each unit and who coordinates it. */
export function Coordinators({ units, unitsHref, onPerson, onUnit, onPeople }: {
  units: TeamUnit[]; unitsHref?: string; onPerson: (person: DelegatePerson) => void; onUnit: (unit: TeamUnit) => void;
  /** Shows who is in the unit. */
  onPeople: (unit: TeamUnit) => void;
}) {
  return <TeamSection hint="· alcançam só a unidade" title="Coordenadores">
    {units.length === 0
      ? <EmptyState action={unitsHref && <Button asChild variant="outline"><Link to={unitsHref}>Criar unidades</Link></Button>}
        description="Um coordenador cuida de uma unidade, e a empresa ainda não tem nenhuma." title="Ainda não há unidades." />
      : <ul className={teamList}>
        {units.map(unit => <li aria-label={unit.name} className="flex flex-wrap items-center gap-x-4 gap-y-2 px-4 py-3" data-no-translate="hints" key={unit.id}>
          <div className="grid min-w-0 flex-[1_1_9rem]">
            <span className="flex flex-wrap items-center gap-2"><strong className="text-sm [overflow-wrap:anywhere]" data-no-translate>{unit.name}</strong>{!unit.isActive && <Badge variant="neutral">Desativada</Badge>}</span>
            <span className="text-xs tabular-nums text-muted-foreground">
              <DrillNumber onOpen={() => onPeople(unit)} value={unit.people}>{pluralize(unit.people, 'pessoa', 'pessoas')}</DrillNumber>
            </span>
          </div>
          <div className="flex min-w-0 flex-[2_1_14rem] flex-wrap gap-1.5">
            {unit.coordinators.length === 0
              ? <span className="inline-flex items-center gap-1.5 text-sm text-warning"><TriangleAlert aria-hidden="true" className="size-4" /> Sem coordenador</span>
              : unit.coordinators.map(member => <button aria-label={`Mudar a coordenação de ${member.name}`} key={member.id} type="button"
                className="m-0 inline-flex min-h-8 max-w-full cursor-pointer items-center gap-1.5 rounded-full border border-border bg-muted/50 py-0.5 pr-3 pl-1 text-[0.8125rem] font-medium hover:bg-accent focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring"
                onClick={() => onPerson({ id: member.id, name: member.name, unitId: member.unitId })}>
                <Avatar className="size-6 text-[0.625rem]" name={member.name} picture={member.picture} /><span className="truncate" data-no-translate>{member.name}</span>
              </button>)}
          </div>
          {unit.isActive && <Button aria-label={`${unit.coordinators.length === 0 ? 'Escolher' : 'Mudar'} quem coordena ${unit.name}`} onClick={() => onUnit(unit)} size="sm" variant="outline">
            {unit.coordinators.length === 0 ? 'Escolher' : 'Mudar'}
          </Button>}
        </li>)}
      </ul>}
  </TeamSection>;
}
