import { useState } from 'react';
import {
  getVideoCaptionsFile, isExternal, putVideoInQueueFront, recastDubPerson, requestVideoCaptions, requestVideoDub, requestVideoTranslation, setVideoCaptionsDisabled, uploadVideoCaptions,
  type DubCasting, type DubVoice, type VideoCaptionState,
} from '@/api';
import { pluralize } from '@/courseEditor/courseFormat';
import { saveFile } from '@/lib/saveFile';
import type { CaptionActions } from './captionActions';
import type { LibraryItem } from './libraryItem';
import { getErrorMessage } from '@/lib/errorMessage';

/** What the operation does with the subtitles, the dub and the Libras of the library's videos. */
export function useCaptionActions({ all, setError, setNotice, setBusy }: {
  all: LibraryItem[]; setError: (error: string) => void; setNotice: (notice: string) => void; setBusy: (busy: boolean) => void;
}) {
  // bumped when videos go into the subtitles queue: the panel reads its progress again
  const [captionsAsked, setCaptionsAsked] = useState(0);

  /** Puts the videos in the subtitles queue (ours only, ready: YouTube and Vimeo have their own). */
  async function caption(videoIds: string[]) {
    const picked = all.filter(item => videoIds.includes(item.video.id) && !isExternal(item.video) && item.video.status === 'Ready');
    if (picked.length === 0) { setError('Só os vídeos enviados para a plataforma e já prontos podem ser legendados.'); return; }
    setError(''); setNotice(''); setBusy(true);
    let asked = 0;
    for (const item of picked) {
      try { await requestVideoCaptions(item.video.id); asked += 1; } catch (failure) { setError(`"${item.video.title}": ${getErrorMessage(failure)}`); }
    }
    setBusy(false);
    setCaptionsAsked(value => value + 1);
    if (asked > 0) setNotice(`${pluralize(asked, 'vídeo foi para', 'vídeos foram para')} a fila de legendas. Acompanhe no painel de Legendas.`);
  }

  const failed = (item: LibraryItem, failure: unknown) => setError(`"${item.video.title}": ${getErrorMessage(failure)}`);

  /** Asks one thing of one video and tells how it went; the new state, or null when it failed. */
  async function attempt(item: LibraryItem, work: () => Promise<VideoCaptionState>, notice: string): Promise<VideoCaptionState | null> {
    setError(''); setNotice('');
    try {
      const state = await work();
      setNotice(notice);
      return state;
    } catch (failure) {
      failed(item, failure);
      return null;
    }
  }

  /** As `attempt`, for what goes to the queue: the panel reads its progress again. */
  const queue = (item: LibraryItem, work: () => Promise<VideoCaptionState>, notice: string) => attempt(item, async () => {
    const state = await work();
    setCaptionsAsked(value => value + 1);
    return state;
  }, notice);

  /** Turns the subtitles of one video off in the player (the file stays) or back on. */
  const captionsOff = (item: LibraryItem, off: boolean) => attempt(item, () => setVideoCaptionsDisabled(item.video.id, off),
    off ? `As legendas de "${item.video.title}" foram desativadas: o player não mostra mais. O arquivo continua guardado.` : `As legendas de "${item.video.title}" voltaram a aparecer no player.`);

  /** Puts the Spanish translation of the video's subtitles in the queue. */
  const translateCaptions = (item: LibraryItem, language: 'es' | 'libras' = 'es') => queue(item, () => requestVideoTranslation(item.video.id, language),
    language === 'libras'
      ? `"${item.video.title}" foi para a fila de Libras. Quando ficar pronto, o player ganha o botão de Libras.`
      : `A legenda de "${item.video.title}" foi para a fila de tradução para espanhol.`);

  /** Puts the Spanish dub of the video in the queue: spoken from its Spanish subtitles. */
  const dubVideo = (item: LibraryItem, voice: DubCasting) => queue(item, () => requestVideoDub(item.video.id, 'es', voice),
    voice === 'each' ? `"${item.video.title}" foi para a fila de dublagem em espanhol, com uma voz para cada pessoa. Leva alguns minutos; depois é só abrir o menu do vídeo e ouvir.`
      : voice === 'male' ? `"${item.video.title}" foi para a fila de dublagem em espanhol, toda com voz masculina. Leva alguns minutos; depois é só abrir o menu do vídeo e ouvir.`
        : `"${item.video.title}" foi para a fila de dublagem em espanhol, toda com voz feminina. Leva alguns minutos; depois é só abrir o menu do vídeo e ouvir.`);

  /** Changes the voice of one person of the dub, which goes to the queue again. */
  const recastPerson = (item: LibraryItem, person: number, voice: DubVoice) => queue(item, () => recastDubPerson(item.video.id, 'es', person, voice),
    `A pessoa ${person} de "${item.video.title}" passa a falar com voz ${voice === 'male' ? 'masculina' : 'feminina'}. A dublagem foi para a fila de novo.`);

  /** "Passar na frente": what the video waits for in the queue goes next. */
  const putInFront = (item: LibraryItem, language: string, dub: boolean) => queue(item, () => putVideoInQueueFront(item.video.id, language, dub),
    `"${item.video.title}" passou na frente da fila: é o próximo, assim que terminar o que está sendo feito agora.`);

  /** Sends a corrected Spanish .vtt: the player shows it as it is and the automatic translation leaves it alone. */
  const uploadCaptions = (item: LibraryItem, file: File) => attempt(item, () => uploadVideoCaptions(item.video.id, 'es', file),
    `A legenda em espanhol de "${item.video.title}" foi trocada pela que você enviou.`);

  /** Saves the subtitles of the video as a .vtt file named after it. */
  async function downloadCaptions(item: LibraryItem, language = 'pt-BR') {
    setError('');
    try {
      const name = item.video.title.replace(/[\\/:*?"<>|]+/g, ' ').replace(/\s+/g, ' ').trim() || 'legenda';
      saveFile(await getVideoCaptionsFile(item.video.id, language), `${name}.${language}.vtt`);
    } catch (failure) {
      failed(item, failure);
    }
  }

  const actionsFor = (item: LibraryItem): CaptionActions => ({
    caption: () => void caption([item.video.id]),
    setOff: off => captionsOff(item, off),
    download: language => void downloadCaptions(item, language),
    translate: language => translateCaptions(item, language),
    upload: file => uploadCaptions(item, file),
    dub: voice => dubVideo(item, voice),
    recast: (person, voice) => recastPerson(item, person, voice),
    front: (language, dub) => putInFront(item, language, dub),
  });

  return { captionsAsked, caption, actionsFor };
}
