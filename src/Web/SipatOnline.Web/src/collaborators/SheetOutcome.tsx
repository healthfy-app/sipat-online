import type { ImportResult } from '@/api';
import { Button } from '@/components/ui/button';
import { pluralize } from '@/courseEditor/courseFormat';
import { cn } from '@/lib/utils';

/** What the load saved, and the accesses to hand over. */
export function SheetOutcome({ result, complete, busy, downloaded, onDownload }: {
  result: ImportResult; complete: boolean; busy: boolean; downloaded: boolean; onDownload: () => void;
}) {
  return <div className="grid gap-3" role="status">
    <p className={cn('m-0 text-sm font-medium', complete ? 'text-success' : 'text-foreground')}>
      {complete ? '' : 'Gravados até agora: '}{result.created} criados · {result.updated} atualizados · {result.unchanged} sem mudança · {result.rejected.length} recusados.
      {(result.passwordsChanged ?? 0) > 0 && ` ${pluralize(result.passwordsChanged!, 'senha trocada', 'senhas trocadas')}.`}
    </p>
    {result.credentials.length > 0 && <div className="grid gap-2 rounded-lg bg-warning-soft p-3 text-sm">
      <p className="m-0">Se quiser, baixe a lista de acessos (nome, login, senha e endereço) para entregar aos colaboradores.</p>
      <Button className="justify-self-start" disabled={busy} onClick={onDownload}>{downloaded ? 'Baixar o arquivo de acessos novamente' : 'Baixar o arquivo de acessos'}</Button>
    </div>}
  </div>;
}
