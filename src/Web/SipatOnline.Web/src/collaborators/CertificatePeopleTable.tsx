import { ChevronDown } from 'lucide-react';
import type { CertificatePeople, CertificatePeopleColumn, CertificatePerson, PersonCertificate } from '@/api';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { SortHead, type Sort } from '@/components/ui/sort';
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table';
import { pluralize } from '@/courseEditor/courseFormat';
import { rowName } from '@/drill/openRow';
import { cn } from '@/lib/utils';
import { CertificateActions, CertificateTraining, issuedOn, PersonList } from './PersonCertificates';

/** One line per person, and under it, when opened, all their certificates. */
function personRows({ person, expanded, onToggle, onPerson, training, cache }: {
  person: CertificatePerson; expanded: boolean; onToggle: (id: string) => void; onPerson: (id: string) => void; training: string | null; cache: Map<string, PersonCertificate[]>;
}) {
  const many = person.count > 1;
  return [
    <TableRow className={cn(expanded && 'border-b-0 bg-accent/40')} key={person.participantId}>
      <TableCell>
        <button className={cn(rowName, 'grid min-w-0')} onClick={() => onPerson(person.participantId)} title="Ver o que fez" type="button">
          <span className="flex items-center gap-2"><strong className="font-semibold" data-no-translate>{person.participantName}</strong>{!person.isActive && <Badge variant="neutral">Inativo</Badge>}</span>
          <span className="text-xs text-muted-foreground">{person.registrationNumber ? `Matrícula ${person.registrationNumber}` : person.login}</span>
        </button>
      </TableCell>
      <TableCell className="text-muted-foreground" data-no-translate>{[person.unitName, person.sectorName].filter(Boolean).join(' · ') || '—'}</TableCell>
      <TableCell>{many
        ? <span className="font-semibold tabular-nums">{pluralize(person.count, 'certificado', 'certificados')}</span>
        : <CertificateTraining certificate={person.latest} />}</TableCell>
      <TableCell className="tabular-nums">{issuedOn(person.latest.issuedAt)}</TableCell>
      <TableCell className="text-right">{many
        ? <Button aria-expanded={expanded} onClick={() => onToggle(person.participantId)} size="sm" variant="outline">
          {expanded ? 'Fechar' : 'Ver todos'}<ChevronDown aria-hidden="true" className={cn('transition-transform', expanded && 'rotate-180')} />
        </Button>
        : <CertificateActions certificate={person.latest} name={person.participantName} />}</TableCell>
    </TableRow>,
    expanded && <TableRow className="bg-accent/40 hover:bg-accent/40" key={`${person.participantId}-list`}>
      <TableCell className="pt-0" colSpan={5}><PersonList cache={cache} person={person} training={training} /></TableCell>
    </TableRow>,
  ];
}

/** The people who were given certificates, a page at a time. The order is the server's: a title asks for another. */
export function CertificatePeopleTable({ page, loading, sort, open, onToggle, onPerson, training, cache }: {
  page: CertificatePeople; loading: boolean; sort: Sort<CertificatePeopleColumn>; open: ReadonlySet<string>; onToggle: (id: string) => void;
  /** Shows how a person is in the training. */
  onPerson: (id: string) => void;
  training: string | null; cache: Map<string, PersonCertificate[]>;
}) {
  return <div className={cn('overflow-x-auto rounded-lg bg-card shadow-card transition-opacity', loading && 'opacity-60')}>
    <Table aria-busy={loading} aria-label="Certificados por colaborador" className="min-w-[44rem]">
      <TableHeader><TableRow>
        <SortHead column="name" sort={sort}>Colaborador</SortHead><SortHead column="unit" sort={sort}>Unidade e setor</SortHead><SortHead column="count" sort={sort}>Certificados</SortHead>
        <SortHead column="latest" sort={sort}>Último emitido</SortHead><TableHead className="text-right"><span className="sr-only">Ações</span></TableHead>
      </TableRow></TableHeader>
      <TableBody>
        {page.people.map(person => personRows({ person, expanded: person.count > 1 && open.has(person.participantId), onToggle, onPerson, training, cache }))}
      </TableBody>
    </Table>
  </div>;
}
