import { FileSpreadsheet } from 'lucide-react';
import type { CompanyRegistry } from '@/api';
import { Button } from '@/components/ui/button';
import { MAX_IMPORT_ROWS } from './importSheet';
import { downloadTemplate } from './importTemplate';

/** What the sheet has to bring, and the model to fill in. */
export function SheetTemplate({ registry, making, onMaking, onProblem }: {
  registry: CompanyRegistry | null; making: boolean; onMaking: (making: boolean) => void; onProblem: (problem: string) => void;
}) {
  return <div className="flex flex-wrap items-start justify-between gap-3 rounded-lg bg-muted/60 p-3 text-sm">
    <p className="m-0 max-w-prose">
      Use uma planilha Excel (.xlsx) ou CSV. <strong>Login, Senha e Nome completo</strong> são obrigatórios;
      e-mail, matrícula, setor e unidade empresarial são opcionais. Até {MAX_IMPORT_ROWS} linhas.
      Antes de gravar, mostramos o que vai acontecer.
    </p>
    <Button disabled={!registry || making} onClick={() => {
      if (!registry) return;
      onMaking(true); onProblem('');
      downloadTemplate(registry)
        .catch(() => onProblem('Não foi possível gerar o modelo. Recarregue a página e tente de novo.'))
        .finally(() => onMaking(false));
    }} size="sm" variant="outline"><FileSpreadsheet /> {making ? 'Gerando…' : 'Baixar modelo'}</Button>
  </div>;
}
