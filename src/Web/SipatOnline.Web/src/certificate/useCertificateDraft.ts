import { useEffect, useState, type FormEvent } from 'react';
import { getCertificateTemplate, saveCertificateTemplate, type CertificateTemplate } from '../api';
import { fitPicture } from '@/lib/fitPicture';
import { readAsBase64 } from '../appearance/readAsBase64';
import { MAX_PICKED_BYTES, slots, untouched, type Draft, type Slot } from './certificateSlots';

/** The pictures of the certificate as saved and as chosen: reading the files and publishing them. */
export function useCertificateDraft() {
  const [saved, setSaved] = useState<CertificateTemplate | null>(null);
  const [drafts, setDrafts] = useState<Record<Slot, Draft>>({ cover: untouched, emblem: untouched, footer: untouched });
  const [fileVersion, setFileVersion] = useState(0);
  const [busy, setBusy] = useState(false);
  const [reading, setReading] = useState(false);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');

  useEffect(() => {
    let current = true;
    getCertificateTemplate()
      .then((template) => { if (current) setSaved(template); })
      .catch((failure: unknown) => { if (current) setError(failure instanceof Error ? failure.message : 'Não foi possível carregar o certificado.'); });
    return () => { current = false; };
  }, []);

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

  function reset() {
    setDrafts({ cover: untouched, emblem: untouched, footer: untouched });
    setFileVersion((value) => value + 1); setError(''); setNotice('');
  }

  async function read(slot: Slot, title: string, maxBytes: number, maxSide: number, limit: string, file?: File) {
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
      setError(failure instanceof Error ? failure.message : 'Não foi possível ler a imagem.');
    } finally { setReading(false); }
  }

  async function save(event: FormEvent) {
    event.preventDefault();
    setBusy(true); setError(''); setNotice('');
    try {
      setSaved(await saveCertificateTemplate({
        coverBase64: drafts.cover.base64, removeCover: drafts.cover.remove,
        emblemBase64: drafts.emblem.base64, removeEmblem: drafts.emblem.remove,
        footerBase64: drafts.footer.base64, removeFooter: drafts.footer.remove,
      }));
      setDrafts({ cover: untouched, emblem: untouched, footer: untouched });
      setFileVersion((value) => value + 1);
      setNotice('Certificado salvo. Vale para os próximos, e os já emitidos ganham as imagens que não tinham.');
    } catch (failure) {
      setError(failure instanceof Error ? failure.message : 'Não foi possível salvar. Suas alterações continuam na prévia.');
    } finally { setBusy(false); }
  }

  return {
    saved, drafts, fileVersion, setFileVersion, busy, reading, error, setError, notice, setNotice, preview, changed, working,
    setDraft, reset, read, save,
  };
}
