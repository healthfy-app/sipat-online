import { useState } from 'react';
import type { PlatformLibraryVideo } from '@/api';
import { Button } from '@/components/ui/button';
import { Dialog } from '@/components/ui/dialog';
import { SegmentedControl } from '@/courseCatalog/SegmentedControl';
import { VideoUploadForm } from './CourseMediaForms';
import ExternalVideoForm from './ExternalVideoForm';
import LibraryVideoPicker from './LibraryVideoPicker';

type Source = 'house' | 'YouTube' | 'Vimeo';

const sources: { value: Source; label: string }[] = [
  { value: 'house', label: 'Nosso vídeo' },
  { value: 'YouTube', label: 'YouTube' },
  { value: 'Vimeo', label: 'Vimeo' },
];

export default function AddVideoDialog({
  courseId,
  availableVideos,
  busy,
  error,
  onBusyChange,
  onClose,
  onError,
  onLink,
  onQueued,
  libraryOnly = false,
}: {
  courseId: string;
  availableVideos: PlatformLibraryVideo[];
  busy: boolean;
  error: string;
  onBusyChange: (busy: boolean) => void;
  onClose: () => void;
  onError: (message: string) => void;
  onLink: (videoId: string) => void;
  onQueued: (count: number) => void;
  /** A company's training: the videos come from what the company can use; sending new ones has its own place. */
  libraryOnly?: boolean;
}) {
  const [videoToLink, setVideoToLink] = useState('');
  const [source, setSource] = useState<Source>('house');

  return (
    <Dialog busy={busy} onClose={onClose} size="lg" title="Adicionar vídeo">
      <div className="grid gap-5">
        {<SegmentedControl disabled={busy} label="Origem do vídeo" onChange={setSource} options={sources} value={source} />}
        {error && <p className="m-0 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">{error}</p>}
        {source === 'house' ? <>
          {availableVideos.length > 0 && (
            <div className="grid gap-3 rounded-lg bg-background p-4">
              <h3 className="m-0 text-sm font-semibold">Vincular da biblioteca</h3>
              <LibraryVideoPicker onChange={setVideoToLink} value={videoToLink} videos={availableVideos} />
              <Button className="justify-self-start" disabled={!videoToLink || busy} variant="outline"
                onClick={() => { const id = videoToLink; setVideoToLink(''); onLink(id); }}>
                Vincular vídeo
              </Button>
            </div>
          )}
          {libraryOnly && availableVideos.length === 0 && <p className="m-0 text-sm text-muted-foreground">Todos os vídeos disponíveis para a sua empresa já estão neste treinamento.</p>}
          {!libraryOnly && <div className="grid gap-3">
            <h3 className="m-0 text-sm font-semibold">Enviar novos vídeos</h3>
            <VideoUploadForm courseId={courseId} onQueued={onQueued} />
          </div>}
        </> : (
          <ExternalVideoForm busy={busy} key={source} onBusyChange={onBusyChange} onError={onError} company={libraryOnly} onLink={onLink} provider={source} />
        )}
      </div>
    </Dialog>
  );
}
