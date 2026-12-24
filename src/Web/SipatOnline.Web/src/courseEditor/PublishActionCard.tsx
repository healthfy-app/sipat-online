import { Check, Minus, TriangleAlert } from 'lucide-react';
import type { PlatformCourse, PlatformCourseStatus } from '@/api';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardDescription, CardFooter, CardHeader, CardTitle } from '@/components/ui/card';
import { ErrorNote } from '@/components/ui/note';
import { cn } from '@/lib/utils';
import { houseVideos } from './courseFormat';

interface ChecklistItem {
  label: string;
  state: 'ready' | 'required' | 'optional';
  text: string;
}

const checkStyles = {
  ready: { mark: 'bg-primary text-primary-foreground', text: 'text-primary', icon: Check },
  required: { mark: 'bg-destructive-soft text-destructive', text: 'text-destructive', icon: TriangleAlert },
  optional: { mark: 'bg-warning-soft text-warning', text: 'text-warning', icon: Minus },
};

function publishChecklist(course: PlatformCourse, title: string, description: string, hasVideos: boolean): ChecklistItem[] {
  return [
    { label: 'Nome do treinamento', state: title.trim() ? 'ready' : 'required', text: title.trim() ? 'Pronto' : 'Obrigatório' },
    { label: 'Descrição', state: description.trim() ? 'ready' : 'required', text: description.trim() ? 'Pronta' : 'Obrigatória' },
    { label: 'Vídeo', state: hasVideos ? 'ready' : 'required', text: hasVideos ? 'Adicionado' : 'Obrigatório' },
    { label: 'Foto do treinamento', state: course.coverUrl ? 'ready' : 'optional', text: course.coverUrl ? 'Adicionada' : 'Opcional' },
  ];
}

/** What the training still lacks to be published, and publishing it or taking it back. */
export default function PublishActionCard({ course, title, description, status, busy, dirty, isSaving, onPublish, onUnpublish }: {
  course: PlatformCourse; title: string; description: string; status: PlatformCourseStatus;
  busy: boolean; dirty: boolean; isSaving: boolean; onPublish: () => void; onUnpublish: () => void;
}) {
  const hasVideos = houseVideos(course.videos).length > 0;
  const isPublished = status === 'Published';
  const checklist = publishChecklist(course, title, description, hasVideos);
  const canPublish = hasVideos && title.trim() !== '' && description.trim() !== '';

  return (
    <Card aria-labelledby="course-publish-action-title" role="region">
      <CardHeader className="flex items-start justify-between gap-4">
        <div className="grid gap-1">
          <CardTitle id="course-publish-action-title">Publicação no catálogo</CardTitle>
          <CardDescription>Ao publicar, o treinamento fica disponível no catálogo. Os vínculos e o progresso das empresas são preservados.</CardDescription>
        </div>
        <Badge variant={isPublished ? 'default' : 'warning'}>{isPublished ? 'No catálogo' : 'Rascunho'}</Badge>
      </CardHeader>
      <CardContent>
        <ul aria-label="Checklist de publicação" className="m-0 grid list-none gap-1.5 p-0">
          {checklist.map((item) => {
            const style = checkStyles[item.state];
            const Icon = style.icon;
            return (
              <li className="grid min-h-10 grid-cols-[1.375rem_minmax(0,1fr)_auto] items-center gap-2.5 rounded-md bg-background px-3 py-1.5" key={item.label}>
                <span aria-hidden="true" className={cn('grid size-[1.375rem] place-items-center rounded-full', style.mark)}><Icon className="size-3" /></span>
                <span className="text-sm">{item.label}</span>
                <strong className={cn('text-xs font-semibold', style.text)}>{item.text}</strong>
              </li>
            );
          })}
        </ul>
        {!hasVideos && (
          <ErrorNote>
            Adicione ao menos um vídeo antes de publicar.
          </ErrorNote>
        )}
      </CardContent>
      <CardFooter>
        <Button className="max-sm:flex-1" disabled={busy || !canPublish || (isPublished && !dirty)} onClick={onPublish}>
          {isSaving ? 'Publicando…' : isPublished && !dirty ? <><Check aria-hidden="true" className="size-4" />Publicado</> : isPublished ? 'Publicar alterações' : 'Publicar agora'}
        </Button>
        {isPublished && <Button className="max-sm:flex-1" disabled={busy} onClick={onUnpublish} variant="outline">Voltar a rascunho</Button>}
      </CardFooter>
    </Card>
  );
}
