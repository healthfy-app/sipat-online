import type { ComponentProps } from 'react';
import { Badge } from '@/components/ui/badge';
import type { BuilderMode } from '@/sipatBuilder/builderMode';
import type { AutoSaveState } from '@/sipatBuilder/useBuilderState';

/** Beside the name: where the training stands, whose it is and whether it is saved. */
export default function HeroBadges({ mode, ready, label, canAutoSave, autoSave, dirty, undelivered }: {
  mode: BuilderMode; ready: boolean;
  label: { text: string; variant: ComponentProps<typeof Badge>['variant'] } | null;
  canAutoSave: boolean; autoSave: AutoSaveState; dirty: boolean; undelivered: boolean;
}) {
  const { template, fixed, watched } = mode;
  return (
    <>
      {label && <Badge variant={label.variant}>{label.text}</Badge>}
      {fixed && ready && <Badge variant="success">Pronto</Badge>}
      {watched && <Badge variant="outline">Da empresa</Badge>}
      {template && <Badge variant="outline">Sem empresa</Badge>}
      {canAutoSave && autoSave === 'saving'
        ? <Badge variant="outline">Salvando...</Badge>
        : dirty
          ? <Badge variant="outline">{canAutoSave ? (autoSave === 'failed' ? 'Não foi possível salvar sozinho: use Salvar rascunho' : 'Salvando em instantes...') : 'Alterações não salvas'}</Badge>
          : undelivered ? <Badge variant="warning">Participantes ainda não atualizados</Badge>
            : canAutoSave && autoSave === 'saved' && <Badge variant="outline">Rascunho salvo automaticamente</Badge>}
    </>
  );
}
