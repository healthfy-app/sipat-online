import { Trash2 } from 'lucide-react';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { cn } from '@/lib/utils';
import { Dropzone } from '../appearance/Dropzone';
import { untouched, type slots } from './certificateSlots';
import type { useCertificateDraft } from './useCertificateDraft';

/** One picture of the certificate: what it is, its preview, the file and taking it off. */
export default function CertificateSlotCard({ definition, certificate }: {
  definition: (typeof slots)[number]; certificate: ReturnType<typeof useCertificateDraft>;
}) {
  const { slot, title, description, pick, hint, maxBytes, maxSide, limit, frame } = definition;
  const { preview, working, drafts, read, fileVersion, setDraft, setFileVersion, setNotice } = certificate;
  const source = preview(slot);
  return (
    <Card aria-labelledby={`certificate-${slot}-title`} role="region">
      <CardHeader>
        <CardTitle id={`certificate-${slot}-title`}>{title}</CardTitle>
        <CardDescription>{description}</CardDescription>
      </CardHeader>
      <CardContent>
        <div className="grid gap-4 sm:grid-cols-[8rem_minmax(0,1fr)]">
          <div className={cn(
            'relative grid w-full place-items-center overflow-hidden rounded-lg border border-border bg-[conic-gradient(var(--color-mist-36)_25%,var(--color-white)_0_50%,var(--color-mist-36)_0_75%,var(--color-white)_0)] bg-[length:14px_14px]',
            frame, slot === 'emblem' && 'rounded-full',
          )}>
            {source
              ? <img alt={`Prévia: ${title.toLowerCase()}`} className={cn('absolute inset-0 size-full', slot === 'cover' ? 'object-cover' : 'object-contain')} src={source} />
              : <span className="px-2 text-center text-xs text-muted-foreground">Sem imagem</span>}
          </div>
          <div className={cn('grid content-start gap-2', slot === 'cover' && 'sm:col-span-2')}>
            <Dropzone
              accept=".png,.jpg,.jpeg,.webp,image/png,image/jpeg,image/webp"
              ariaLabel={`Selecionar ${title.toLowerCase()}`}
              disabled={working}
              fileName={drafts[slot].name}
              hint={hint}
              id={`certificate-${slot}`}
              onFile={(file) => void read(slot, title, maxBytes, maxSide, limit, file)}
              resetKey={fileVersion}
              title={pick}
            />
            {source && (
              <Button data-write className="justify-self-start" disabled={working} size="sm" variant="ghost"
                onClick={() => { setDraft(slot, { ...untouched, remove: true }); setFileVersion((value) => value + 1); setNotice(''); }}>
                <Trash2 /> Remover
              </Button>
            )}
          </div>
        </div>
      </CardContent>
    </Card>
  );
}
