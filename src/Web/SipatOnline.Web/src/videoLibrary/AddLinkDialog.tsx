import { useState } from 'react';
import { Dialog } from '@/components/ui/dialog';
import { SegmentedControl } from '@/courseCatalog/SegmentedControl';
import ExternalVideoForm from '@/courseEditor/ExternalVideoForm';

type Provider = 'YouTube' | 'Vimeo';

const providers: { value: Provider; label: string }[] = [
  { value: 'YouTube', label: 'YouTube' },
  { value: 'Vimeo', label: 'Vimeo' },
];

/** A YouTube or Vimeo video put in the platform's library by its link. */
export default function AddLinkDialog({ onAdded, onClose, company = false }: { onAdded: (title: string) => void; onClose: () => void; company?: boolean }) {
  const [provider, setProvider] = useState<Provider>('YouTube');
  const [busy, setBusy] = useState(false);

  return <Dialog busy={busy} onClose={onClose} size="lg" title="Adicionar do YouTube ou Vimeo">
    <div className="grid gap-5">
      <SegmentedControl className="justify-self-start" disabled={busy} label="Origem do vídeo" onChange={setProvider} options={providers} value={provider} />
      <ExternalVideoForm busy={busy} key={provider} onBusyChange={setBusy} onError={() => undefined} company={company} onLink={(_, title) => onAdded(title)} provider={provider} />
    </div>
  </Dialog>;
}
