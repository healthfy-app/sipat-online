import { Captions, CaptionsOff, ChevronsUp, Download } from 'lucide-react';
import type { RefObject } from 'react';
import type { VideoCaptionState } from '@/api';
import { DropdownMenuItem, DropdownMenuSeparator } from '@/components/ui/dropdown-menu';
import { showState, type CaptionActions } from './captionActions';
import LibrasMenuItems from './LibrasMenuItems';
import SpanishMenuItems from './SpanishMenuItems';

/** The subtitles, dub and Libras of one video, inside its "⋯" menu: the operation's own videos, once they are ready. */
export default function CaptionMenuItems({ videoId, captionState, onState, captions, captionPicker }: {
  videoId: string; captionState: VideoCaptionState | null; onState: (state: VideoCaptionState) => void; captions: CaptionActions;
  /** The hidden file field of the card, opened to send a corrected subtitle. */
  captionPicker: RefObject<HTMLInputElement | null>;
}) {
  const captionsOff = captionState?.status === 'Disabled';
  return <>
    <DropdownMenuItem onSelect={captions.caption}><Captions /> Legendar este vídeo</DropdownMenuItem>
    {captionState?.status === 'Queued' && <DropdownMenuItem onSelect={() => showState(captions.front('pt-BR', false), onState)}><ChevronsUp /> Passar a legenda na frente da fila</DropdownMenuItem>}
    {captionState?.hasCaptions && <>
      <DropdownMenuItem onSelect={() => showState(captions.setOff(!captionsOff), onState)}>
        {captionsOff ? <><Captions /> Ativar legendas</> : <><CaptionsOff /> Desativar legendas</>}
      </DropdownMenuItem>
      <DropdownMenuItem onSelect={() => captions.download()}><Download /> Baixar legenda (.vtt)</DropdownMenuItem>
      {!captionsOff && <>
        <DropdownMenuSeparator />
        <SpanishMenuItems captionPicker={captionPicker} captions={captions} captionState={captionState} onState={onState} videoId={videoId} />
        <DropdownMenuSeparator />
        <LibrasMenuItems captions={captions} captionState={captionState} onState={onState} />
      </>}
    </>}
  </>;
}
