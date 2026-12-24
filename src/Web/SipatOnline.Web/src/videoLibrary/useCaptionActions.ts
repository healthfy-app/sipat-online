import { useState } from 'react';
import {
  getVideoCaptionsFile, isExternal, putVideoInQueueFront, recastDubPerson, requestVideoCaptions, requestVideoDub, requestVideoTranslation, setVideoCaptionsDisabled, uploadVideoCaptions,
  type DubCasting, type DubVoice, type VideoCaptionState,
} from '@/api';
import { pluralize } from '@/courseEditor/courseFormat';
import { saveFile } from '@/lib/saveFile';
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

  /** Turns the subtitles of one video off in the player (the file stays) or back on; the new state, or null when it failed. */
  async function captionsOff(item: LibraryItem, off: boolean): Promise<VideoCaptionState | null> {
    setError(''); setNotice('');
    try {
      const state = await setVideoCaptionsDisabled(item.video.id, off);
      setNotice(off ? `As legendas de "${item.video.title}" foram desativadas: o player não mostra mais. O arquivo continua guardado.` : `As legendas de "${item.video.title}" voltaram a aparecer no player.`);
      return state;
    } catch (failure) {
      setError(`"${item.video.title}": ${getErrorMessage(failure)}`);
      return null;
    }
  }

  /** Puts the Spanish translation of the video's subtitles in the queue; the new state, or null when it failed. */
  async function translateCaptions(item: LibraryItem, language: 'es' | 'libras' = 'es'): Promise<VideoCaptionState | null> {
    setError(''); setNotice('');
    try {
      const state = await requestVideoTranslation(item.video.id, language);
      setCaptionsAsked(value => value + 1);
      setNotice(language === 'libras'
        ? `"${item.video.title}" foi para a fila de Libras. Quando ficar pronto, o player ganha o botão de Libras.`
        : `A legenda de "${item.video.title}" foi para a fila de tradução para espanhol.`);
      return state;
    } catch (failure) {
      setError(`"${item.video.title}": ${getErrorMessage(failure)}`);
      return null;
    }
  }

  /** Puts the Spanish dub of the video in the queue: spoken from its Spanish subtitles; the new state, or null when it failed. */
  async function dubVideo(item: LibraryItem, voice: DubCasting): Promise<VideoCaptionState | null> {
    setError(''); setNotice('');
    try {
      const state = await requestVideoDub(item.video.id, 'es', voice);
      setCaptionsAsked(value => value + 1);
      setNotice(voice === 'each' ? `"${item.video.title}" foi para a fila de dublagem em espanhol, com uma voz para cada pessoa. Leva alguns minutos; depois é só abrir o menu do vídeo e ouvir.`
        : voice === 'male' ? `"${item.video.title}" foi para a fila de dublagem em espanhol, toda com voz masculina. Leva alguns minutos; depois é só abrir o menu do vídeo e ouvir.`
        : `"${item.video.title}" foi para a fila de dublagem em espanhol, toda com voz feminina. Leva alguns minutos; depois é só abrir o menu do vídeo e ouvir.`);
      return state;
    } catch (failure) {
      setError(`"${item.video.title}": ${getErrorMessage(failure)}`);
      return null;
    }
  }

  /** Changes the voice of one person of the dub, which goes to the queue again; the new state, or null when it failed. */
  async function recastPerson(item: LibraryItem, person: number, voice: DubVoice): Promise<VideoCaptionState | null> {
    setError(''); setNotice('');
    try {
      const state = await recastDubPerson(item.video.id, 'es', person, voice);
      setCaptionsAsked(value => value + 1);
      setNotice(`A pessoa ${person} de "${item.video.title}" passa a falar com voz ${voice === 'male' ? 'masculina' : 'feminina'}. A dublagem foi para a fila de novo.`);
      return state;
    } catch (failure) {
      setError(`"${item.video.title}": ${getErrorMessage(failure)}`);
      return null;
    }
  }

  /** "Passar na frente": what the video waits for in the queue goes next; the new state, or null when it failed. */
  async function putInFront(item: LibraryItem, language: string, dub: boolean): Promise<VideoCaptionState | null> {
    setError(''); setNotice('');
    try {
      const state = await putVideoInQueueFront(item.video.id, language, dub);
      setCaptionsAsked(value => value + 1);
      setNotice(`"${item.video.title}" passou na frente da fila: é o próximo, assim que terminar o que está sendo feito agora.`);
      return state;
    } catch (failure) {
      setError(`"${item.video.title}": ${getErrorMessage(failure)}`);
      return null;
    }
  }

  /** Sends a corrected Spanish .vtt: the player shows it as it is and the automatic translation leaves it alone. */
  async function uploadCaptions(item: LibraryItem, file: File): Promise<VideoCaptionState | null> {
    setError(''); setNotice('');
    try {
      const state = await uploadVideoCaptions(item.video.id, 'es', file);
      setNotice(`A legenda em espanhol de "${item.video.title}" foi trocada pela que você enviou.`);
      return state;
    } catch (failure) {
      setError(`"${item.video.title}": ${getErrorMessage(failure)}`);
      return null;
    }
  }

  /** Saves the subtitles of the video as a .vtt file named after it. */
  async function downloadCaptions(item: LibraryItem, language = 'pt-BR') {
    setError('');
    try {
      const name = item.video.title.replace(/[\\/:*?"<>|]+/g, ' ').replace(/\s+/g, ' ').trim() || 'legenda';
      saveFile(await getVideoCaptionsFile(item.video.id, language), `${name}.${language}.vtt`);
    } catch (failure) {
      setError(`"${item.video.title}": ${getErrorMessage(failure)}`);
    }
  }

  return { captionsAsked, caption, captionsOff, translateCaptions, dubVideo, recastPerson, putInFront, uploadCaptions, downloadCaptions };
}
