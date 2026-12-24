import { useEffect, useState, type FormEvent } from 'react';
import { getCertificateTemplate, saveCertificateTemplate, type CertificateTemplate } from '../api';
import { fitPicture } from '@/lib/fitPicture';
import { readAsBase64 } from '../appearance/readAsBase64';
import { MAX_PICKED_BYTES, slots, untouched, type Draft, type Slot, type SlotDefinition } from './certificateSlots';
import { getErrorMessage } from '@/lib/errorMessage';
import { useSending } from '@/lib/useSending';

/** The pictures of the certificate as saved and as chosen: reading the files and publishing them. */
export function useCertificateDraft() {
  const [saved, setSaved] = useState<CertificateTemplate | null>(null);
  const [drafts, setDrafts] = useState<Record<Slot, Draft>>({ cover: untouched, emblem: untouched, footer: untouched });
  const [fileVersion, setFileVersion] = useState(0);
  const { busy, error, setError, send } = useSending();
  const [reading, setReading] = useState(false);
  const [notice, setNotice] = useState('');

  useEffect(() => {
    let current = true;
    getCertificateTemplate()
      .then((template) => { if (current) setSaved(template); })
      .catch((failure: unknown) => { if (current) setError(getErrorMessage(failure, 'Não foi possível carregar o certificado.')); });
    return () => { current = false; };
  }, [setError]);

  const reference = (slot: Slot) => saved?.[`${slot}Reference`] ?? null;
  const preview = (slot: Slot) => {
    const draft = drafts[slot];
    return draft.remove ? null : draft.base64 ? `data:${draft.type};base64,${draft.base64}` : reference(slot);
  };
  const changed = slots.some(({ slot }) => drafts[slot].base64 !== null || (drafts[slot].remove && reference(slot) !== null));
  const working = busy || reading;

  function setDraft(slot: Slot, draft: Draft) {
    setDrafts((current) => ({ ...current, [slot]: draft }));
  }

  /** Nothing chosen any more, and the file fields empty. */
  function clearDrafts() {
    setDrafts({ cover: untouched, emblem: untouched, footer: untouched });
    setFileVersion((value) => value + 1);
  }

  function reset() {
    clearDrafts(); setError(''); setNotice('');
  }

  async function read({ slot, title, maxBytes, maxSide, limit }: SlotDefinition, file?: File) {
    setError(''); setNotice('');
    if (!file) return;
    if (!['image/png', 'image/jpeg', 'image/webp'].includes(file.type) || file.size < 1 || file.size > MAX_PICKED_BYTES) {
      setError(`${title}: selecione uma imagem PNG, JPEG ou WebP. O arquivo anterior foi mantido.`);
      return;
    }
    setReading(true);
    try {
      // redrawn as a plain PNG of the right size: whatever the designer exported, the certificate can draw it
      const fitted = await fitPicture(file, maxSide, maxBytes);
      if (fitted !== null) {
        setDraft(slot, { base64: fitted, type: 'image/png', remove: false, name: file.name });
        return;
      }
      // a browser that cannot redraw it: the file goes as it is, when it is one the certificate takes
      if (file.type === 'image/webp' || file.size > maxBytes) {
        setError(`${title}: não foi possível ajustar esta imagem. Envie um PNG ou JPEG de até ${limit}. O arquivo anterior foi mantido.`);
        return;
      }
      const base64 = await readAsBase64(file, 'Não foi possível ler a imagem. Selecione o arquivo novamente.');
      setDraft(slot, { base64, type: file.type, remove: false, name: file.name });
    } catch (failure) {
      setError(getErrorMessage(failure, 'Não foi possível ler a imagem.'));
    } finally { setReading(false); }
  }

  async function save(event: FormEvent) {
    event.preventDefault();
    setNotice('');
    await send(async () => {
      setSaved(await saveCertificateTemplate({
        coverBase64: drafts.cover.base64, removeCover: drafts.cover.remove,
        emblemBase64: drafts.emblem.base64, removeEmblem: drafts.emblem.remove,
        footerBase64: drafts.footer.base64, removeFooter: drafts.footer.remove,
      }));
      clearDrafts();
      setNotice('Certificado salvo. Vale para os próximos, e os já emitidos ganham as imagens que não tinham.');
    }, 'Não foi possível salvar. Suas alterações continuam na prévia.');
  }

  return {
    saved, drafts, fileVersion, setFileVersion, busy, reading, error, setError, notice, setNotice, preview, changed, working,
    setDraft, reset, read, save,
  };
}
