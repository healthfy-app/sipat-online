import { useId } from 'react';
import { RotateCw } from 'lucide-react';
import { Button } from '@/components/ui/button';
import { formatBytes } from '@/courseEditor/courseFormat';
import { checkVideoFile, discardAllInterrupted, enqueueUploads, type useUploadQueue } from './uploadQueue';

/** The uploads left halfway the last time: choosing the same files again continues them. */
export default function InterruptedList({ interrupted }: { interrupted: ReturnType<typeof useUploadQueue>['interrupted'] }) {
  const resumeInputId = useId();

  function pickToResume(files: FileList | null) {
    if (!files) return;
    enqueueUploads(Array.from(files).filter((file) => !checkVideoFile(file)).map((file) => ({ file, title: '' })));
  }

  return (
    <div className="grid gap-2 border-b border-border bg-warning-soft/60 px-4 py-3">
      <p className="m-0 text-[0.8125rem] leading-snug">
        <strong>{interrupted.length === 1 ? '1 envio ficou pela metade' : `${interrupted.length} envios ficaram pela metade`}</strong>
        {' '}da última vez. Escolha os mesmos arquivos para continuar de onde parou.
      </p>
      <ul className="m-0 grid max-h-24 list-none gap-0.5 overflow-y-auto p-0 text-xs text-muted-foreground">
        {interrupted.map((entry) => (
          <li className="truncate" data-no-translate="hints" key={entry.key} title={entry.fileName}><span data-no-translate>{entry.fileName}</span> · {formatBytes(entry.sizeBytes)}</li>
        ))}
      </ul>
      <div className="flex flex-wrap gap-2">
        <label className="inline-flex h-8 cursor-pointer items-center gap-2 rounded-md bg-primary px-3 text-[0.8125rem] font-semibold text-primary-foreground hover:bg-primary/90 has-[:focus-visible]:outline-2 has-[:focus-visible]:outline-offset-2 has-[:focus-visible]:outline-ring max-[640px]:h-10"
          htmlFor={resumeInputId}>
          <RotateCw className="size-4" aria-hidden="true" /> Escolher arquivos
          <input accept="video/mp4,video/webm,.mp4,.webm" className="sr-only" id={resumeInputId} multiple
            onChange={(event) => { pickToResume(event.target.files); event.target.value = ''; }} type="file" />
        </label>
        <Button className="max-[640px]:h-10" onClick={discardAllInterrupted} size="sm" variant="ghost">Descartar</Button>
      </div>
    </div>
  );
}
