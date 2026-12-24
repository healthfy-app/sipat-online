import { Search } from 'lucide-react';
import type { CommentDesk } from '@/api';
import { Field } from '@/components/ui/field';
import { Input, NativeSelect } from '@/components/ui/input';

/** Which training and which words the comments are narrowed to. */
export function CommentsFilters({ trainings, trainingId, onTraining, query, onQuery }: {
  trainings: CommentDesk['trainings'];
  trainingId: string;
  onTraining: (id: string) => void;
  query: string;
  onQuery: (query: string) => void;
}) {
  return (
    <div className="flex flex-wrap items-end gap-3">
      {trainings.length > 1 && <Field className="min-w-48 flex-1 sm:max-w-xs" htmlFor="comments-training" label="Treinamento">
        <NativeSelect id="comments-training" onChange={event => onTraining(event.target.value)} value={trainingId}>
          <option value="">Todos os treinamentos</option>
          {trainings.map(training => <option data-no-translate="name" key={training.id} value={training.id}>{training.title}</option>)}
        </NativeSelect>
      </Field>}
      <label className="relative flex min-w-48 flex-1 items-center text-muted-foreground sm:max-w-md">
        <Search aria-hidden="true" className="pointer-events-none absolute left-3 size-4" />
        <Input aria-label="Buscar nos comentários" className="pl-9" onChange={event => onQuery(event.target.value)} placeholder="Buscar por palavra, pessoa ou vídeo" type="search" value={query} />
      </label>
    </div>
  );
}
