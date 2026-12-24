import type { DubCasting, DubPerson, DubVoice, VideoDubState } from '@/api';
import { formatDuration } from '@/courseEditor/courseFormat';

/** What the dub part of the video's menu says. */

export const dubInTheQueue = (dub?: VideoDubState) => dub?.status === 'Queued' || dub?.status === 'Running';

/** Asked with a voice for each person and ready with nobody told apart: the server used a single voice. */
export const spokeAsOne = (dub?: VideoDubState) => dub?.voice === 'each' && dub.status === 'Ready' && dub.hasAudio && dub.people.length === 0;

const readyIn = (voice?: DubCasting) => (voice === 'male' ? 'Dublagem: pronta, voz masculina' : 'Dublagem: pronta, voz feminina');

export function dubTitle(dub?: VideoDubState): string {
  if (dub?.status === 'Queued') return 'Dublagem: na fila';
  if (dub?.status === 'Running') return 'Dublagem: dublando';
  if (dub?.status === 'Failed') return 'Dublagem: deu erro';
  if (!dub?.hasAudio) return 'Dublagem';
  if (dub.voice !== 'each') return readyIn(dub.voice);
  if (dub.people.length === 0) return 'Dublagem: pronta, com uma voz só';
  return dub.people.length === 1 ? readyIn(dub.people[0].voice) : `Dublagem: pronta, ${dub.people.length} vozes`;
}

/** The three ways of asking for the dub, in the order of the menu. */
export function castingChoices(again: boolean): { casting: DubCasting; label: string }[] {
  return [
    { casting: 'each', label: again ? 'Dublar de novo com uma voz para cada pessoa' : 'Dublar com uma voz para cada pessoa' },
    { casting: 'female', label: again ? 'Dublar tudo de novo com voz feminina' : 'Dublar tudo com voz feminina' },
    { casting: 'male', label: again ? 'Dublar tudo de novo com voz masculina' : 'Dublar tudo com voz masculina' },
  ];
}

/** Changing the voice of one person: to the other one, which the label names. */
export function recastChoice(person: DubPerson): { voice: DubVoice; label: string } {
  const voice = person.voice === 'male' ? 'female' : 'male';
  const at = formatDuration(person.speaksAt * 1000);
  return { voice, label: `Pessoa ${person.number}, fala aos ${at}: trocar para voz ${voice === 'male' ? 'masculina' : 'feminina'}` };
}
