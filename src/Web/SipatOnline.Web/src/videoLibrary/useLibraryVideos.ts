import { useCallback, useEffect, useState } from 'react';
import { listCompanyVideos, listPlatformCompanies, listPlatformLibraryVideos, listSubjects, listVideoCompanies, listVideoSubjects } from '@/api';
import { useWhenUploaded } from '@/videoUploads/useWhenUploaded';
import type { Choice } from './AssociateVideosDialog';
import { keepUnchanged, type LibraryItem } from './libraryItem';
import { getErrorMessage } from '@/lib/errorMessage';
import { useWhileSeen } from '@/lib/useWhileSeen';

/** A company's own videos: the room it has, whether it accepted the terms for sending, and whether its plan sends at all. */
interface LibraryRoom { usedBytes: number; quotaBytes: number; termsAccepted: boolean; canSend: boolean }

/** The videos of the page and what goes with them, loaded and kept up to date while uploads finish and videos are prepared. */
export function useLibraryVideos(company: boolean, setError: (error: string) => void) {
  const [items, setItems] = useState<LibraryItem[] | null>(null);
  const [room, setRoom] = useState<LibraryRoom | null>(null);
  const [subjects, setSubjects] = useState<Choice[]>([]);
  const [videoSubjects, setVideoSubjectMap] = useState<Map<string, string[]>>(new Map());
  const [companies, setCompanies] = useState<Choice[]>([]);
  const [videoCompanies, setVideoCompanyMap] = useState<Map<string, string[]>>(new Map());

  const loadVideos = useCallback(async (): Promise<LibraryItem[]> => {
    if (company) {
      const mine = await listCompanyVideos();
      setRoom({ usedBytes: mine.usedBytes, quotaBytes: mine.quotaBytes, termsAccepted: mine.termsAccepted, canSend: mine.canSend });
      return mine.videos.map(item => ({ video: item.video, trainings: item.trainings, uses: item.trainings.length }));
    }
    return (await listPlatformLibraryVideos()).map(item => ({ video: item.video, trainings: [], uses: item.courseCount }));
  }, [company]);

  const load = useCallback(async () => {
    try {
      // the assuntos and the companies come apart: the videos still show if they fail
      if (!company) {
        Promise.all([listSubjects(), listVideoSubjects()]).then(([list, links]) => {
          setSubjects(list.map(item => ({ id: item.id, title: item.name })).sort((a, b) => a.title.localeCompare(b.title, 'pt-BR')));
          setVideoSubjectMap(new Map(links.map(item => [item.videoId, item.subjectIds])));
        }, () => undefined);
        Promise.all([listPlatformCompanies(), listVideoCompanies()]).then(([list, rows]) => {
          setCompanies(list.map(item => ({ id: item.id, title: item.name })).sort((a, b) => a.title.localeCompare(b.title, 'pt-BR')));
          setVideoCompanyMap(new Map(rows.map(item => [item.videoId, item.companyIds])));
          // without them a private video would pass for a public one: it is said
        }, failure => setError(`Não foi possível ler as empresas dos vídeos, e um vídeo privado pode aparecer como público. ${getErrorMessage(failure)}`));
      }
      setItems(await loadVideos());
    } catch (failure) {
      setError(getErrorMessage(failure));
      setItems(current => current ?? []);
    }
  }, [company, loadVideos, setError]);
  useEffect(() => { void load(); }, [load]);

  // each video the upload finishes shows up here
  useWhenUploaded(() => loadVideos().then(setItems, () => undefined));

  // while a video is being prepared, look again quietly until it is ready (or failed); a round with nothing new redraws nothing
  const preparing = items?.some(item => item.video.status === 'Processing' || item.video.status === 'Uploading') ?? false;
  useWhileSeen(() => loadVideos().then(next => setItems(current => keepUnchanged(current, next)), () => undefined), preparing ? 15_000 : null);

  return { items, room, subjects, setSubjects, videoSubjects, setVideoSubjectMap, companies, videoCompanies, load };
}
