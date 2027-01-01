import type { CompanyComments } from '@/api';
import CompanyAvatar from '@/companies/CompanyAvatar';
import OpenCompany from '@/companies/OpenCompany';
import { useOpenCompany } from '@/companies/useOpenCompany';
import { Badge } from '@/components/ui/badge';
import { EmptyState } from '@/components/ui/page';
import { SortHead, useSort, sorted, type SortValue } from '@/components/ui/sort';
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table';
import { commentTime } from '@/comments/commentText';
import { commentTabPage } from '@/comments/desk/commentTab';
import { DrillText } from '@/drill/DrillNumber';
import { whole } from '@/lib/format';

const waitingIn = (company: CompanyComments) => company.questions + company.reported;

type Column = 'name' | 'questions' | 'reported' | 'comments' | 'last';

const values: Record<Column, (company: CompanyComments) => SortValue> = {
  name: company => company.name,
  questions: company => company.questions,
  reported: company => company.reported,
  comments: company => company.comments,
  last: company => (company.lastAt ? Date.parse(company.lastAt) : null),
};

/** How many comments of a company there are, and they open inside it. What waits for someone is in yellow; none is a quiet zero. */
function Count({ of: count, waiting = false, onOpen }: { of: number; waiting?: boolean; onOpen: (() => void) | null }) {
  if (count === 0) return <span className="text-muted-foreground">0</span>;
  const written = waiting ? <Badge className="tabular-nums" variant="warning">{whole(count)}</Badge> : whole(count);
  return onOpen ? <DrillText onOpen={onOpen} says="Ver na empresa">{written}</DrillText> : written;
}

/** Every company with its comments in numbers, the ones with something waiting first; reading and answering is inside each one. */
export function CompanyCommentsList({ companies }: { companies: CompanyComments[] }) {
  const sort = useSort<Column>('questions', 'descending', key => (key === 'name' ? 'ascending' : 'descending'));
  const open = useOpenCompany();
  const wayTo = (company: CompanyComments, page: string) => (company.isActive ? open(company.id, page) : null);
  if (companies.length === 0) return <EmptyState title="Nenhuma empresa cadastrada" />;
  // what waits for someone decides the draws of any column
  const waiting = [...companies].sort((a, b) => waitingIn(b) - waitingIn(a) || b.comments - a.comments || a.name.localeCompare(b.name, 'pt-BR'));
  const shown = sorted(waiting, values[sort.key], sort.direction);
  return <div><Table panel aria-label="Comentários por empresa">
    <TableHeader><TableRow>
      <SortHead column="name" sort={sort}>Empresa</SortHead>
      <SortHead className="text-right" column="questions" sort={sort}>Sem resposta</SortHead>
      <SortHead className="text-right" column="reported" sort={sort}>Denunciados</SortHead>
      <SortHead className="text-right max-md:hidden" column="comments" sort={sort}>Comentários</SortHead>
      <SortHead className="max-lg:hidden" column="last" sort={sort}>Último</SortHead>
      <TableHead scope="col"><span className="sr-only">Abrir</span></TableHead>
    </TableRow></TableHeader>
    <TableBody>{shown.map(company => <TableRow key={company.id}>
      <TableCell><span className="flex min-w-0 items-center gap-3">
        <CompanyAvatar className="max-sm:hidden" name={company.name} />
        <span className="grid justify-items-start gap-1">
          <strong className="font-medium wrap-anywhere" data-no-translate>{company.name}</strong>
          {!company.isActive ? <Badge variant="neutral">Inativa</Badge> : !company.enabled && <Badge variant="neutral">Comentários desligados</Badge>}
        </span>
      </span></TableCell>
      <TableCell className="text-right tabular-nums"><Count of={company.questions} onOpen={wayTo(company, commentTabPage('questions'))} waiting /></TableCell>
      <TableCell className="text-right tabular-nums"><Count of={company.reported} onOpen={wayTo(company, commentTabPage('reported'))} waiting /></TableCell>
      <TableCell className="text-right tabular-nums max-md:hidden"><Count of={company.comments} onOpen={wayTo(company, commentTabPage('all'))} /></TableCell>
      <TableCell className="whitespace-nowrap text-muted-foreground max-lg:hidden">{company.lastAt ? commentTime(company.lastAt) : '—'}</TableCell>
      <TableCell className="text-right">{company.isActive && <OpenCompany companyId={company.id} label={`Abrir os comentários da ${company.name}`} page="comentarios" />}</TableCell>
    </TableRow>)}</TableBody>
  </Table></div>;
}
