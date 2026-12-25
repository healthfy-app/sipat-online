import { useRef, useState, type FormEvent } from 'react';
import { videoLinkExample } from '@/addresses';
import { createCompanyExternalVideo, createExternalPlatformVideo, type PlatformCourseVideo } from '@/api';
import { Button } from '@/components/ui/button';
import { Field } from '@/components/ui/field';
import { Input } from '@/components/ui/input';
import ExternalVideoPreview from '@/videoPreview/ExternalVideoPreview';
import { formatDuration } from './courseFormat';
import { externalIdFromLink } from './externalLink';
import { getErrorMessage } from '@/lib/errorMessage';
import { limits } from '@/lib/limits';

/** A YouTube or Vimeo video by its link: the library and the training's editor add it the same way. */
export default function ExternalVideoForm({ provider, busy, onBusyChange, onError, onLink, company = false }: {
  provider: 'YouTube' | 'Vimeo';
  /** Added by a company: it becomes one of the company's own videos. */
  company?: boolean;
  busy: boolean;
  onBusyChange: (busy: boolean) => void;
  onError: (message: string) => void;
  onLink: (videoId: string, title: string) => void;
}) {
  const [url, setUrl] = useState('');
  const [title, setTitle] = useState('');
  const [minutes, setMinutes] = useState('');
  // the real length, read from the provider's player in the preview; the minutes are only a fallback
  const [readMs, setReadMs] = useState<number | null>(null);
  const [linkError, setLinkError] = useState('');
  const submitting = useRef(false);
  const externalId = externalIdFromLink(provider, url);
  const minutesValid = /^[1-9]\d*$/.test(minutes);
  const durationMs = readMs ?? (minutesValid ? Number(minutes) * 60000 : null);
  const canAdd = !!externalId && title.trim() !== '' && durationMs !== null && !busy;

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!canAdd || submitting.current) return;
    submitting.current = true;
    setLinkError('');
    onError('');
    onBusyChange(true);
    let created: PlatformCourseVideo;
    try {
      created = await (company ? createCompanyExternalVideo : createExternalPlatformVideo)({
        provider,
        url: url.trim(),
        title: title.trim(),
        durationMilliseconds: durationMs,
      });
    } catch (failure) {
      submitting.current = false;
      setLinkError(getErrorMessage(failure));
      return;
    } finally {
      onBusyChange(false);
    }
    onLink(created.id, created.title);
  }

  return (
    <form className="grid gap-4" onSubmit={(event) => void submit(event)}>
      <Field error={linkError} htmlFor="external-video-url" label="Link do vídeo">
        <Input aria-invalid={linkError ? true : undefined} id="external-video-url" onChange={(event) => { setUrl(event.target.value); setLinkError(''); setReadMs(null); }}
          placeholder={videoLinkExample[provider]} value={url} />
      </Field>
      {externalId && (
        <ExternalVideoPreview key={externalId} onDuration={(seconds) => setReadMs(Math.round(seconds * 1000))}
          title={`Prévia de ${title.trim() || 'vídeo'}`} video={{ provider, externalId }} />
      )}
      <Field htmlFor="external-video-title" label="Título">
        <Input id="external-video-title" maxLength={limits.videoTitle} onChange={(event) => setTitle(event.target.value)} value={title} />
      </Field>
      {readMs !== null
        ? <p className="m-0 text-sm">Duração: <strong>{formatDuration(readMs)}</strong> <span className="text-muted-foreground">(lida do vídeo)</span></p>
        : (
          <Field error={minutes === '' || minutesValid ? undefined : 'Informe os minutos em número inteiro.'} htmlFor="external-video-minutes" label="Duração (min)">
            <Input id="external-video-minutes" inputMode="numeric" onChange={(event) => setMinutes(event.target.value)} value={minutes} />
          </Field>
        )}
      <p className="m-0 text-xs leading-relaxed text-muted-foreground">Conta no progresso e no certificado: o participante assiste em sequência, sem pular.</p>
      <Button className="justify-self-start" disabled={!canAdd} type="submit">Adicionar</Button>
    </form>
  );
}
