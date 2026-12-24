import { useState } from 'react';
import {
  removePlatformCourseCover,
  setPlatformCourseCover,
  type PlatformCourse,
} from '@/api';
import { Button } from '@/components/ui/button';
import FilePicker from '@/components/ui/file-picker';
import { maxCoverBytes } from './courseFormat';
import { getErrorMessage } from '@/lib/errorMessage';

export function CourseCoverEditor({
  course,
  onBusyChange,
  onChanged,
  onError,
}: {
  course: PlatformCourse;
  onBusyChange: (busy: boolean) => void;
  onChanged: (message: string) => Promise<void>;
  onError: (message: string) => void;
}) {
  const [isBusy, setIsBusy] = useState(false);

  async function run(action: () => Promise<unknown>, message: string) {
    onError('');
    setIsBusy(true);
    onBusyChange(true);
    try {
      await action();
      await onChanged(message);
    } catch (coverError) {
      onError(getErrorMessage(coverError));
    } finally {
      setIsBusy(false);
      onBusyChange(false);
    }
  }

  function handlePick(file: File | null) {
    if (!file) return;
    if (file.size > maxCoverBytes) {
      onError('A foto excede o limite de 2 MB.');
      return;
    }
    void run(() => setPlatformCourseCover(course.id, file), 'A foto do treinamento foi atualizada.');
  }

  return (
    <div className="grid gap-3">
      {course.coverUrl ? (
        <img alt="Foto atual do treinamento" className="aspect-video w-full rounded-md object-cover" src={course.coverUrl} />
      ) : (
        <div
          aria-label={`Prévia da capa de ${course.title}`}
          className="grid aspect-video w-full content-center justify-items-center gap-1.5 overflow-hidden rounded-md border border-dashed border-input bg-[radial-gradient(ellipse_at_80%_10%,--alpha(var(--color-signal)/35%),transparent_55%),linear-gradient(145deg,var(--brand-soft),var(--canvas))] p-4 text-center"
        >
          <span className="text-[0.625rem] font-bold tracking-[0.1em] text-primary">PRÉVIA DA CAPA</span>
          <strong className="max-w-full text-lg leading-tight [overflow-wrap:anywhere] [text-wrap:balance]" data-no-translate>{course.title}</strong>
          <small className="text-xs text-muted-foreground">Imagem opcional · formato 16:9</small>
        </div>
      )}
      <div className="flex flex-wrap items-center gap-2">
        <FilePicker
          accept="image/png,image/jpeg,image/webp"
          buttonLabel={course.coverUrl ? 'Trocar foto' : 'Escolher foto'}
          disabled={isBusy}
          id="platform-course-cover-file"
          onChange={handlePick}
        />
        {course.coverUrl && (
          <Button disabled={isBusy} variant="ghost"
            onClick={() => void run(() => removePlatformCourseCover(course.id), 'A foto do treinamento foi removida.')}>
            Remover foto
          </Button>
        )}
      </div>
      <p className="m-0 text-xs text-muted-foreground">PNG, JPEG ou WebP; até 2 MB. Formato 16:9 recomendado.</p>
    </div>
  );
}
