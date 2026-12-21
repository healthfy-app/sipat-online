import { useEffect, useState } from 'react';
import { listPlatformOperators, type PlatformOperator } from '@/api';
import { Button } from '@/components/ui/button';
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table';
import { getErrorMessage } from '@/courseEditor/courseFormat';
import { brasiliaDay } from '@/lib/format';
import AddOperatorDialog from './AddOperatorDialog';

/** Who has the whole platform, and giving it to someone else. */
export default function OperatorsSection({ ownLogin }: { ownLogin: string }) {
  const [operators, setOperators] = useState<PlatformOperator[] | null>(null);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  const [isAdding, setIsAdding] = useState(false);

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
    <section aria-labelledby="platform-settings-operators" className="settings-section">
      <div className="section-heading">
        <div>
          <p className="eyebrow">ACESSO TOTAL</p>
          <h2 id="platform-settings-operators">Superusuários</h2>
        </div>
        <Button onClick={() => setIsAdding(true)}>Novo superusuário</Button>
      </div>
      <p className="muted-copy">Entram por este endereço e cuidam de todas as empresas.</p>
      {notice && <p className="my-3 rounded-md bg-accent px-3 py-2 text-sm font-medium text-accent-foreground" role="status">{notice}</p>}
      {error && <p className="my-3 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">{error}</p>}
      {!operators && !error && <p className="muted-copy" role="status">Carregando...</p>}
      {operators && (
        <Table>
          <TableHeader>
            <TableRow><TableHead>Nome</TableHead><TableHead>Login</TableHead><TableHead>Desde</TableHead></TableRow>
          </TableHeader>
          <TableBody>
            {operators.map((operator) => (
              <TableRow key={operator.id}>
                <TableCell className="font-medium">
                  {operator.displayName}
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
    </section>
  );
}
