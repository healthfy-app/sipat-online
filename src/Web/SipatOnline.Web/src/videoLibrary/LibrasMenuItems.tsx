import { ChevronsUp, Hand } from 'lucide-react';
import type { VideoCaptionState } from '@/api';
import { DropdownMenuItem, DropdownMenuLabel } from '@/components/ui/dropdown-menu';
import { showState, type CaptionActions } from './captionActions';

type Translation = VideoCaptionState['translations'][number];

function stateText(libras: Translation | undefined) {
  if (libras?.status === 'Queued') return ': na fila';
  if (libras?.status === 'Running') return ': preparando';
  if (libras?.status === 'Failed') return ': deu erro';
  if (libras?.engine === 'vlibras-word-by-word') return ': pronta, palavra por palavra';
  return libras?.hasCaptions ? ': pronta' : '';
}

/** The Libras of one video. */
export default function LibrasMenuItems({ captionState, onState, captions }: {
  captionState: VideoCaptionState; onState: (state: VideoCaptionState) => void; captions: CaptionActions;
}) {
  const libras = captionState.translations.find(item => item.language === 'libras');
  return <>
    <DropdownMenuLabel>Libras{stateText(libras)}</DropdownMenuLabel>
    {libras?.status === 'Failed' && libras.error && <DropdownMenuItem disabled>{libras.error.slice(0, 90)}</DropdownMenuItem>}
    <DropdownMenuItem onSelect={() => showState(captions.translate('libras'), onState)}><Hand /> {libras?.hasCaptions ? 'Gerar Libras de novo' : 'Gerar Libras (VLibras)'}</DropdownMenuItem>
    {libras?.status === 'Queued' && <DropdownMenuItem onSelect={() => showState(captions.front('libras', false), onState)}><ChevronsUp /> Passar Libras na frente da fila</DropdownMenuItem>}
  </>;
}
