import { deleteCompanyVideo, deletePlatformVideo } from '@/api';
import { pluralize } from '@/courseEditor/courseFormat';
import { useShownSelection } from '@/lib/useShownSelection';
import type { LibraryItem } from './libraryItem';
import { getErrorMessage } from '@/lib/errorMessage';

/** The videos picked on the page, and deleting them: one from its card, or all the picked ones. */
export function useVideoSelection({ all, shownIds, listKeys, company, load, setError, setNotice, setBusy }: {
  all: LibraryItem[]; shownIds: string[]; listKeys: readonly unknown[]; company: boolean; load: () => Promise<void>;
  setError: (error: string) => void; setNotice: (notice: string) => void; setBusy: (busy: boolean) => void;
}) {
  const { selected, setSelected } = useShownSelection(shownIds, listKeys);

  const removeOne = (videoId: string) => (company ? deleteCompanyVideo(videoId) : deletePlatformVideo(videoId));

  async function remove(item: LibraryItem) {
    const usage = item.uses > 0 ? ` Ele está em ${pluralize(item.uses, 'treinamento', 'treinamentos')}.` : '';
    if (!window.confirm(`Excluir o vídeo "${item.video.title}"?${usage} O arquivo é apagado e isso não pode ser desfeito.`)) return;
    setError(''); setNotice(''); setBusy(true);
    try {
      await removeOne(item.video.id);
      setSelected(current => { const next = new Set(current); next.delete(item.video.id); return next; });
      await load();
      setNotice(`O vídeo "${item.video.title}" foi excluído.`);
    } catch (failure) { setError(getErrorMessage(failure)); } finally { setBusy(false); }
  }

  /** Deletes the checked videos one by one; one that cannot go (in use, for instance) stays checked and is reported. */
  async function removeSelected() {
    const picked = all.filter(item => selected.has(item.video.id));
    const inUse = picked.filter(item => item.uses > 0).length;
    const usage = inUse > 0 ? ` ${pluralize(inUse, 'deles está', 'deles estão')} em treinamentos.` : '';
    if (!window.confirm(`Excluir ${pluralize(picked.length, 'vídeo', 'vídeos')}?${usage} Os arquivos são apagados e isso não pode ser desfeito.`)) return;
    setError(''); setNotice(''); setBusy(true);
    const failed: string[] = [];
    let firstError = '';
    for (const item of picked) {
      try { await removeOne(item.video.id); } catch (failure) {
        failed.push(item.video.id);
        firstError ||= `"${item.video.title}": ${getErrorMessage(failure)}`;
      }
    }
    setSelected(new Set(failed));
    await load();
    setBusy(false);
    const done = picked.length - failed.length;
    if (done > 0) setNotice(`${pluralize(done, 'vídeo excluído', 'vídeos excluídos')}.`);
    if (failed.length > 0) setError(`${failed.length === 1 ? '1 vídeo não pôde ser excluído e continua selecionado' : `${failed.length} vídeos não puderam ser excluídos e continuam selecionados`}. ${firstError}`);
  }

  const toggle = (videoId: string, checked: boolean) => setSelected(current => {
    const next = new Set(current);
    if (checked) next.add(videoId); else next.delete(videoId);
    return next;
  });

  return { selected, setSelected, toggle, remove, removeSelected };
}
