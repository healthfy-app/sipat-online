import { acceptCompanyVideoTerms, removeVideoThumbnail, renameVideo, setVideoThumbnail } from '@/api';
import { getErrorMessage } from '@/lib/errorMessage';
import { checkVideoFile, enqueueUploads, titleFromFileName } from '@/videoUploads/uploadQueue';
import type { LibraryItem } from './libraryItem';

type Screen = {
  company: boolean;
  /** On a plan without the company's own videos, choosing files opens the upgrade instead of sending. */
  tasting: boolean;
  onUpgrade: () => void;
  load: () => Promise<void>;
  setError: (error: string) => void;
  setNotice: (notice: string) => void;
};

/** What the page does with the videos themselves: sending files, accepting the terms, renaming and changing pictures. */
export function useLibraryActions({ company, tasting, onUpgrade, load, setError, setNotice }: Screen) {
  function send(files: FileList | File[] | null) {
    if (!files || files.length === 0) return;
    if (tasting) { onUpgrade(); return; }
    setError('');
    const list = Array.from(files);
    const refused = list.map(file => ({ file, problem: checkVideoFile(file) })).find(item => item.problem);
    if (refused) setError(`${refused.file.name}: ${refused.problem}`);
    enqueueUploads(list.filter(file => !checkVideoFile(file)).map(file => ({ file, title: titleFromFileName(file.name) })));
  }

  async function agree() {
    setError('');
    try { await acceptCompanyVideoTerms(); await load(); } catch (failure) { setError(getErrorMessage(failure)); }
  }

  async function rename(item: LibraryItem, title: string) {
    const next = title.trim();
    if (!next || next === item.video.title) return;
    try { await renameVideo(item.video.id, next, company); await load(); } catch (failure) { setError(getErrorMessage(failure)); }
  }

  async function changeThumbnail(item: LibraryItem, image: File | null) {
    setError('');
    try {
      if (image) await setVideoThumbnail(item.video.id, image, company); else await removeVideoThumbnail(item.video.id, company);
      await load();
      setNotice(image ? `Miniatura de "${item.video.title}" trocada.` : `"${item.video.title}" voltou a mostrar um quadro do vídeo.`);
    } catch (failure) { setError(getErrorMessage(failure)); }
  }

  return { send, agree, rename, changeThumbnail };
}
