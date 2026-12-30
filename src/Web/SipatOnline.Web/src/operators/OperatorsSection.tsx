import { useEffect, useState } from 'react';
import { listPlatformOperators, type PlatformOperator } from '@/api';
import { Button } from '@/components/ui/button';
import { ErrorNote } from '@/components/ui/note';
import { SettingsSection, settingsNote } from '@/components/ui/settings';
import { SortHead, useSort, sorted, type SortValue } from '@/components/ui/sort';
import { Table, TableBody, TableCell, TableHeader, TableRow } from '@/components/ui/table';
import { brasiliaDay } from '@/lib/format';
import AddOperatorDialog from './AddOperatorDialog';
import { getErrorMessage } from '@/lib/errorMessage';

type Column = 'name' | 'login' | 'since';

const values: Record<Column, (operator: PlatformOperator) => SortValue> = {
  name: operator => operator.displayName,
  login: operator => operator.loginIdentifier,
  since: operator => Date.parse(operator.createdAt),
};

/** Who has the whole platform, and giving it to someone else. */
export default function OperatorsSection({ ownLogin }: { ownLogin: string }) {
  const [operators, setOperators] = useState<PlatformOperator[] | null>(null);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  const [isAdding, setIsAdding] = useState(false);
  const sort = useSort<Column>('name');

  useEffect(() => {
    let current = true;
    listPlatformOperators().then(
      (found) => { if (current) setOperators(found); },
      (loadError: unknown) => { if (current) setError(getErrorMessage(loadError)); },
    );
    return () => { current = false; };
  }, []);

  function handleCreated(operator: PlatformOperator) {
    setOperators((known) => [...(known ?? []), operator].sort((one, other) => one.displayName.localeCompare(other.displayName, 'pt-BR')));
    setNotice(`${operator.displayName} já pode entrar com o login ${operator.loginIdentifier}.`);
    setIsAdding(false);
  }

  return (
    <SettingsSection action={<Button onClick={() => setIsAdding(true)}>Novo superusuário</Button>} eyebrow="ACESSO TOTAL" title="Superusuários" titleId="platform-settings-operators">
      <p className={settingsNote}>Entram por este endereço e cuidam de todas as empresas.</p>
      {notice && <p className="my-3 rounded-md bg-accent px-3 py-2 text-sm font-medium text-accent-foreground" role="status">{notice}</p>}
      <ErrorNote className="my-3">{error}</ErrorNote>
      {!operators && !error && <p className={settingsNote} role="status">Carregando...</p>}
      {operators && (
        <Table>
          <TableHeader>
            <TableRow><SortHead column="name" sort={sort}>Nome</SortHead><SortHead column="login" sort={sort}>Login</SortHead><SortHead column="since" sort={sort}>Desde</SortHead></TableRow>
          </TableHeader>
          <TableBody>
            {sorted(operators, values[sort.key], sort.direction).map((operator) => (
              <TableRow key={operator.id}>
                <TableCell className="font-medium">
                  <span data-no-translate>{operator.displayName}</span>
                  {operator.loginIdentifier === ownLogin && <span className="font-normal text-muted-foreground"> (você)</span>}
                  {!operator.isActive && <span className="font-normal text-muted-foreground"> (sem acesso)</span>}
                </TableCell>
                <TableCell>{operator.loginIdentifier}</TableCell>
                <TableCell>{brasiliaDay(operator.createdAt)}</TableCell>
              </TableRow>
            ))}
          </TableBody>
        </Table>
      )}
      {isAdding && <AddOperatorDialog onClose={() => setIsAdding(false)} onCreated={handleCreated} />}
    </SettingsSection>
  );
}
