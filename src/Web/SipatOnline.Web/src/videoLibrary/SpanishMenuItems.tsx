import { ChevronsUp, CloudUpload, Download, Languages } from 'lucide-react';
import type { RefObject } from 'react';
import type { VideoCaptionState } from '@/api';
import { DropdownMenuItem, DropdownMenuLabel } from '@/components/ui/dropdown-menu';
import { showState, type CaptionActions } from './captionActions';
import DubMenuItems from './DubMenuItems';

type Translation = VideoCaptionState['translations'][number];

function stateText(spanish: Translation | undefined) {
  if (spanish?.status === 'Queued') return ': na fila';
  if (spanish?.status === 'Running') return ': traduzindo';
  if (spanish?.status === 'Failed') return ': deu erro';
  if (spanish?.revised) return ': revisada';
  return spanish?.hasCaptions ? ': pronta' : '';
}

/** The Spanish subtitles and dub of one video. */
export default function SpanishMenuItems({ videoId, captionState, onState, captions, captionPicker }: {
  videoId: string; captionState: VideoCaptionState; onState: (state: VideoCaptionState) => void; captions: CaptionActions;
  captionPicker: RefObject<HTMLInputElement | null>;
}) {
  const spanish = captionState.translations.find(item => item.language === 'es');
  const dub = captionState.dubs?.find(item => item.language === 'es');
  const front = (dubbed: boolean) => showState(captions.front('es', dubbed), onState);
  return <>
    <DropdownMenuLabel>Espanhol{stateText(spanish)}</DropdownMenuLabel>
    <DropdownMenuItem onSelect={() => showState(captions.translate(), onState)}><Languages /> {spanish?.hasCaptions ? 'Traduzir de novo' : 'Traduzir para espanhol'}</DropdownMenuItem>
    {spanish?.status === 'Queued' && <DropdownMenuItem onSelect={() => front(false)}><ChevronsUp /> Passar a tradução na frente da fila</DropdownMenuItem>}
    {spanish?.hasCaptions && <DropdownMenuItem onSelect={() => captions.download('es')}><Download /> Baixar legenda em espanhol</DropdownMenuItem>}
    <DropdownMenuItem onSelect={() => captionPicker.current?.click()}><CloudUpload /> Enviar legenda corrigida</DropdownMenuItem>
    {spanish?.hasCaptions && <DubMenuItems dub={dub} onDub={captions.dub} onFront={() => front(true)} onRecast={captions.recast} onState={onState} videoId={videoId} />}
  </>;
}
