import { useEffect, type Dispatch, type SetStateAction } from 'react';
import { acceptCompanyVideoTerms, listCompanyVideos } from '@/api';
import { checkVideoFile, enqueueUploads, isActive, onVideoUploaded, titleFromFileName, useUploadQueue } from '@/videoUploads/uploadQueue';
import type { Catalog } from '@/sipatBuilder/model';
import type { BuilderState } from '@/sipatBuilder/useBuilderState';
import { getErrorMessage } from '@/lib/errorMessage';

/** The tag of an upload sent from a day: the day's key follows it. */
const dayTag = 'day:';

/** A video sent from a day, already with the company, waiting to be prepared. */
export interface PreparingVideo { videoId: string; dayKey: string; title: string }

/** Videos sent from a day: they become the company's, and come onto that day when they are ready. */
export function useDayUploads(state: BuilderState, { catalog, refreshContent, preparing, setPreparing, ownUnitOnly }: {
  catalog: Catalog | null; refreshContent: () => Promise<void>;
  preparing: PreparingVideo[]; setPreparing: Dispatch<SetStateAction<PreparingVideo[]>>;
  /** A coordinator: only the company's administrator accepts the terms of the first sending. */
  ownUnitOnly: boolean;
}) {
  const { setDays, setDirty, setNotice, setError } = state;
  const uploads = useUploadQueue();

  // a video that finished sending is the company's now; sent from a day, it waits here to be prepared
  useEffect(() => onVideoUploaded(item => {
    const video = item.video;
    if (video && item.tag?.startsWith(dayTag)) setPreparing(current => [...current, { videoId: video.id, dayKey: item.tag!.slice(dayTag.length), title: item.title }]);
    void refreshContent().catch(() => undefined);
  }), [refreshContent, setPreparing]);
  // ready: it goes onto the day it was sent from
  useEffect(() => {
    if (!catalog) return;
    const ready = preparing.filter(item => catalog.videos.has(item.videoId));
    if (ready.length === 0) return;
    setDays(current => current.map(day => {
      const placed = day.videos.filter((id): id is string => !!id);
      const mine = ready.filter(item => item.dayKey === day.key && !placed.includes(item.videoId)).map(item => item.videoId);
      return mine.length === 0 ? day : { ...day, videos: [...placed, ...mine] };
    }));
    setDirty(true);
    setPreparing(current => current.filter(item => !catalog.videos.has(item.videoId)));
    setNotice(ready.length === 1 ? `"${ready[0].title}" entrou no dia. Salve para guardar.` : `${ready.length} vídeos entraram nos dias. Salve para guardar.`);
  }, [catalog, preparing, setDays, setDirty, setPreparing, setNotice]);

  async function sendToDay(dayKey: string, files: File[]) {
    setError('');
    try {
      if (!(await listCompanyVideos()).termsAccepted) {
        // it is the company that says so, once
        if (ownUnitOnly) { setError('Antes do primeiro envio, o administrador da empresa precisa confirmar que os vídeos são dela.'); return; }
        if (!window.confirm('Os vídeos que você enviar são da sua empresa: ela tem o direito de usá-los e a autorização de imagem de quem aparece neles. Concorda?')) return;
        await acceptCompanyVideoTerms();
      }
      const refused = files.map(file => ({ file, problem: checkVideoFile(file) })).find(item => item.problem);
      if (refused) setError(`${refused.file.name}: ${refused.problem}`);
      enqueueUploads(files.filter(file => !checkVideoFile(file)).map(file => ({ file, title: titleFromFileName(file.name) })), undefined, `${dayTag}${dayKey}`);
    } catch (failure) { setError(getErrorMessage(failure)); }
  }

  // what is on its way to each day: still sending, or with the company and being prepared
  const arriving = new Map<string, { id: string; title: string; status: string }[]>();
  const onItsWay = (dayKey: string, row: { id: string; title: string; status: string }) => arriving.set(dayKey, [...(arriving.get(dayKey) ?? []), row]);
  for (const item of uploads.items) {
    if (!item.tag?.startsWith(dayTag) || !(isActive(item.status) || item.status === 'failed')) continue;
    onItsWay(item.tag.slice(dayTag.length), {
      id: item.id, title: item.title,
      status: item.status === 'failed' ? 'não enviado' : `${item.totalBytes > 0 ? Math.round((item.sentBytes / item.totalBytes) * 100) : 0}%`,
    });
  }
  for (const item of preparing) onItsWay(item.dayKey, { id: item.videoId, title: item.title, status: 'preparando…' });

  return { arriving, sendToDay };
}
