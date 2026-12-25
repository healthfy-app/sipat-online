import { isExternal } from '@/api';
import { Dialog } from '@/components/ui/dialog';
import { ExternalVideoFrame } from '@/videoPreview/ExternalVideoPreview';
import VideoPreview from '@/videoPreview/VideoPreview';
import type { CatalogVideo } from '@/sipatBuilder/model';
import { videoTime } from './VideoCard';

/** A video of the list, played over the page. */
export default function TrayVideoDialog({ video, source, place, onClose }: {
  video: CatalogVideo; source: NonNullable<CatalogVideo['source']>;
  /** Where it already is, as "Dia 2". */
  place: string | undefined;
  onClose: () => void;
}) {
  return <Dialog description={<>{videoTime(video)}{place && <> · já está no {place}</>}</>} named onClose={onClose} size="lg" title={video.title}>
    <div className="aspect-video overflow-hidden rounded-xl bg-moss-780 [&_.video-preview]:size-full [&_video]:size-full [&_video]:object-contain">
      {isExternal(source)
        ? <ExternalVideoFrame title={video.title} video={source} />
        : <VideoPreview preload="metadata" src={source.fileUrl} title={video.title} versions={source} />}
    </div>
  </Dialog>;
}
