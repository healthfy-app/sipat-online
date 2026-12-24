import { AudioLines, ChevronsUp, Headphones, UserRound } from 'lucide-react';
import { videoDubUrl, type DubCasting, type DubVoice, type VideoCaptionState, type VideoDubState } from '@/api';
import { DropdownMenuItem, DropdownMenuLabel } from '@/components/ui/dropdown-menu';
import { castingChoices, dubInTheQueue, dubTitle, recastChoice, spokeAsOne } from './dubLabels';

/** The Spanish dub of one video, inside its "⋯" menu: how it stands, asking for it and each person's voice. */
export default function DubMenuItems({ videoId, dub, onDub, onRecast, onFront, onState }: {
  videoId: string; dub?: VideoDubState; onState: (state: VideoCaptionState) => void;
  onDub: (casting: DubCasting) => Promise<VideoCaptionState | null>;
  onRecast?: (person: number, voice: DubVoice) => Promise<VideoCaptionState | null>;
  /** Puts the dub that waits in the queue next. */
  onFront?: () => void;
}) {
  const apply = (asked: Promise<VideoCaptionState | null>) => void asked.then(state => { if (state) onState(state); });
  return <>
    <DropdownMenuLabel>{dubTitle(dub)}</DropdownMenuLabel>
    {dub?.status === 'Failed' && dub.error && <DropdownMenuItem disabled>{dub.error.slice(0, 90)}</DropdownMenuItem>}
    {spokeAsOne(dub) && <DropdownMenuItem disabled>Não deu para separar as pessoas deste vídeo.</DropdownMenuItem>}
    {castingChoices(!!dub?.hasAudio).map(({ casting, label }) => <DropdownMenuItem key={casting} onSelect={() => apply(onDub(casting))}><AudioLines /> {label}</DropdownMenuItem>)}
    {onRecast && !dubInTheQueue(dub) && dub?.people.map(person => {
      const { voice, label } = recastChoice(person);
      return <DropdownMenuItem key={person.number} onSelect={() => apply(onRecast(person.number, voice))}><UserRound /> {label}</DropdownMenuItem>;
    })}
    {onFront && dub?.status === 'Queued' && <DropdownMenuItem onSelect={onFront}><ChevronsUp /> Passar a dublagem na frente da fila</DropdownMenuItem>}
    {dub?.hasAudio && <DropdownMenuItem onSelect={() => window.open(videoDubUrl(videoId, 'es'), '_blank', 'noopener')}><Headphones /> Ouvir a dublagem</DropdownMenuItem>}
  </>;
}
