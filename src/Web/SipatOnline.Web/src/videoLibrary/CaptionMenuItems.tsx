import { AudioLines, ChevronsUp, Hand, Captions, CaptionsOff, CloudUpload, Download, Headphones, Languages } from 'lucide-react';
import type { RefObject } from 'react';
import { isExternal, videoDubUrl, type DubVoice, type PlatformCourseVideo, type VideoCaptionState } from '@/api';
import { DropdownMenuItem, DropdownMenuLabel, DropdownMenuSeparator } from '@/components/ui/dropdown-menu';

/** The subtitles, dub and Libras of one video, inside its "⋯" menu (only the operation's page offers them). */
export default function CaptionMenuItems({ video, captionState, onState: setCaptionState, captionPicker, onCaption, onCaptionsOff, onDownloadCaptions, onTranslateCaptions, onUploadCaptions, onDub, onFront }: {
  video: PlatformCourseVideo; captionState: VideoCaptionState | null; onState: (state: VideoCaptionState) => void;
  /** The hidden file field of the card, opened to send a corrected subtitle. */
  captionPicker: RefObject<HTMLInputElement | null>;
  onCaption?: () => void;
  onCaptionsOff?: (off: boolean) => Promise<VideoCaptionState | null>; onDownloadCaptions?: (language?: string) => void;
  onTranslateCaptions?: (language?: 'es' | 'libras') => Promise<VideoCaptionState | null>; onUploadCaptions?: (file: File) => Promise<VideoCaptionState | null>;
  onDub?: (voice: DubVoice) => Promise<VideoCaptionState | null>;
  onFront?: (language: string, dub: boolean) => Promise<VideoCaptionState | null>;
}) {
  const ownVideo = video.status === 'Ready' && !isExternal(video);
  const hasCaptions = !!captionState?.hasCaptions;
  const captionsOff = captionState?.status === 'Disabled';
  const spanish = captionState?.translations.find(item => item.language === 'es');
  const dub = captionState?.dubs?.find(item => item.language === 'es');
  const libras = captionState?.translations.find(item => item.language === 'libras');
  // only the operation's own videos are in the queue
  const front = onFront && ownVideo ? (language: string, dub: boolean) => void onFront(language, dub).then(state => { if (state) setCaptionState(state); }) : undefined;
  return <>
    {onCaption && ownVideo && <DropdownMenuItem onSelect={onCaption}><Captions /> Legendar este vídeo</DropdownMenuItem>}
    {front && captionState?.status === 'Queued' && <DropdownMenuItem onSelect={() => front('pt-BR', false)}><ChevronsUp /> Passar a legenda na frente da fila</DropdownMenuItem>}
    {onCaptionsOff && ownVideo && hasCaptions && <DropdownMenuItem onSelect={() => void onCaptionsOff(!captionsOff).then(state => { if (state) setCaptionState(state); })}>
      {captionsOff ? <><Captions /> Ativar legendas</> : <><CaptionsOff /> Desativar legendas</>}
    </DropdownMenuItem>}
    {onDownloadCaptions && ownVideo && hasCaptions && <DropdownMenuItem onSelect={() => onDownloadCaptions()}><Download /> Baixar legenda (.vtt)</DropdownMenuItem>}
    {onTranslateCaptions && ownVideo && hasCaptions && !captionsOff && <>
      <DropdownMenuSeparator />
      <DropdownMenuLabel>Espanhol{spanish?.status === 'Queued' ? ': na fila' : spanish?.status === 'Running' ? ': traduzindo' : spanish?.status === 'Failed' ? ': deu erro' : spanish?.revised ? ': revisada' : spanish?.hasCaptions ? ': pronta' : ''}</DropdownMenuLabel>
      <DropdownMenuItem onSelect={() => void onTranslateCaptions().then(state => { if (state) setCaptionState(state); })}><Languages /> {spanish?.hasCaptions ? 'Traduzir de novo' : 'Traduzir para espanhol'}</DropdownMenuItem>
      {front && spanish?.status === 'Queued' && <DropdownMenuItem onSelect={() => front('es', false)}><ChevronsUp /> Passar a tradução na frente da fila</DropdownMenuItem>}
      {spanish?.hasCaptions && onDownloadCaptions && <DropdownMenuItem onSelect={() => onDownloadCaptions('es')}><Download /> Baixar legenda em espanhol</DropdownMenuItem>}
      {onUploadCaptions && <DropdownMenuItem onSelect={() => captionPicker.current?.click()}><CloudUpload /> Enviar legenda corrigida</DropdownMenuItem>}
      {onDub && spanish?.hasCaptions && <>
        <DropdownMenuLabel>Dublagem{dub?.status === 'Queued' ? ': na fila' : dub?.status === 'Running' ? ': dublando' : dub?.status === 'Failed' ? ': deu erro' : dub?.hasAudio ? (dub.voice === 'male' ? ': pronta, voz masculina' : ': pronta, voz feminina') : ''}</DropdownMenuLabel>
        {dub?.status === 'Failed' && dub.error && <DropdownMenuItem disabled>{dub.error.slice(0, 90)}</DropdownMenuItem>}
        <DropdownMenuItem onSelect={() => void onDub('female').then(state => { if (state) setCaptionState(state); })}><AudioLines /> {dub?.hasAudio ? 'Dublar de novo com voz feminina' : 'Dublar com voz feminina'}</DropdownMenuItem>
        <DropdownMenuItem onSelect={() => void onDub('male').then(state => { if (state) setCaptionState(state); })}><AudioLines /> {dub?.hasAudio ? 'Dublar de novo com voz masculina' : 'Dublar com voz masculina'}</DropdownMenuItem>
        {front && dub?.status === 'Queued' && <DropdownMenuItem onSelect={() => front('es', true)}><ChevronsUp /> Passar a dublagem na frente da fila</DropdownMenuItem>}
        {dub?.hasAudio && <DropdownMenuItem onSelect={() => window.open(videoDubUrl(video.id, 'es'), '_blank', 'noopener')}><Headphones /> Ouvir a dublagem</DropdownMenuItem>}
      </>}
      <DropdownMenuSeparator />
      <DropdownMenuLabel>Libras{libras?.status === 'Queued' ? ': na fila' : libras?.status === 'Running' ? ': preparando' : libras?.status === 'Failed' ? ': deu erro' : libras?.engine === 'vlibras-word-by-word' ? ': pronta, palavra por palavra' : libras?.hasCaptions ? ': pronta' : ''}</DropdownMenuLabel>
      {libras?.status === 'Failed' && libras.error && <DropdownMenuItem disabled>{libras.error.slice(0, 90)}</DropdownMenuItem>}
      <DropdownMenuItem onSelect={() => void onTranslateCaptions('libras').then(state => { if (state) setCaptionState(state); })}><Hand /> {libras?.hasCaptions ? 'Gerar Libras de novo' : 'Gerar Libras (VLibras)'}</DropdownMenuItem>
      {front && libras?.status === 'Queued' && <DropdownMenuItem onSelect={() => front('libras', false)}><ChevronsUp /> Passar Libras na frente da fila</DropdownMenuItem>}
    </>}
  </>;
}
