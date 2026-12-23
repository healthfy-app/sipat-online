import { useCallback, useEffect, useState } from 'react';
import { listCompanyVideos, listPlatformCompanies, listPlatformLibraryVideos, listSubjects, listVideoCompanies, listVideoSubjects } from '@/api';
import { getErrorMessage } from '@/courseEditor/courseFormat';
import { onVideoUploaded } from '@/videoUploads/uploadQueue';
import type { Choice } from './AssociateVideosDialog';
import { keepUnchanged, type LibraryItem } from './libraryItem';

/** A company's own videos: the room it has, whether it accepted the terms for sending, and whether its plan sends at all. */
export interface LibraryRoom { usedBytes: number; quotaBytes: number; termsAccepted: boolean; canSend: boolean }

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
        }, () => undefined);
      }
      setItems(await loadVideos());
    } catch (failure) {
      setError(getErrorMessage(failure));
      setItems(current => current ?? []);
    }
  }, [company, loadVideos, setError]);
  useEffect(() => { void load(); }, [load]);

  // each video the upload finishes shows up here; many close together cause one reload
  useEffect(() => {
    let timer: number | undefined;
    const stop = onVideoUploaded(() => {
      window.clearTimeout(timer);
      timer = window.setTimeout(() => { loadVideos().then(setItems, () => undefined); }, 1500);
    });
    return () => { stop(); window.clearTimeout(timer); };
  }, [loadVideos]);

  // while a video is being prepared, look again quietly until it is ready (or failed); a hidden tab waits to be seen
  const preparing = items?.some(item => item.video.status === 'Processing' || item.video.status === 'Uploading') ?? false;
  useEffect(() => {
    if (!preparing) return;
    // only what changed is replaced: a round with nothing new redraws nothing
    const timer = window.setInterval(() => { if (!document.hidden) loadVideos().then(next => setItems(current => keepUnchanged(current, next)), () => undefined); }, 15_000);
    return () => window.clearInterval(timer);
  }, [preparing, loadVideos]);

  return { items, room, subjects, setSubjects, videoSubjects, setVideoSubjectMap, companies, videoCompanies, load };
}
