import { saveCommentSettings } from '@/api';
import { Switch } from '@/components/ui/field';
import { sayError } from '@/lib/errorMessage';
import { useSending } from '@/lib/useSending';

/** The company's switch: off, the participants neither see nor write; on again, everything is where it was. */
export default function Enabled({ enabled, onChanged, onTry }: { enabled: boolean; onChanged: (enabled: boolean) => void; /** A demonstration: nothing is turned on or off. */ onTry?: () => void }) {
  const { busy, error, send } = useSending(sayError);
  const change = (next: boolean) => send(async () => onChanged((await saveCommentSettings(next)).enabled));
  return <div className="grid gap-1.5">
    <Switch checked={enabled} disabled={busy} id="comments-enabled" label={enabled ? 'Comentários ligados' : 'Comentários desligados'}
      description={enabled ? 'Os participantes leem e escrevem embaixo de cada vídeo.' : 'Os participantes não veem nem escrevem. O que já foi escrito volta quando você ligar.'}
      onChange={event => (onTry ? onTry() : void change(event.target.checked))} />
    {error && <p className="m-0 text-sm font-medium text-destructive" role="alert">{error}</p>}
  </div>;
}
