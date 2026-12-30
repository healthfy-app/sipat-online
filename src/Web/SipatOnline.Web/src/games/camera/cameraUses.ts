import type { GamificationGameType } from '@/api';
import type { Gesture } from './GestureDrawing';
import type { CameraReading, TrackerKind } from './readings';
import { createSwing } from './swing';
import { chooseAt } from './useHeadChoice';

/** Something to be done once in front of the camera before the game: what is asked, and whether it is being done. */
interface CameraStep {
  title: string; tip: string;
  /** The gesture asked for, drawn beside the words. */
  shows: Gesture;
  /** For how long, in milliseconds. */
  hold: number;
  done: (reading: CameraReading, now: number) => boolean;
}

export interface CameraUse {
  tracker: TrackerKind;
  /** How the game is played with it, for who is deciding. */
  offer: string;
  /** The same in full, read before the camera is asked for, and the gestures drawn, each with what it answers. */
  how: string;
  shown: { gesture: Gesture; means: string; tone?: 'good' | 'bad' }[];
  steps: () => CameraStep[];
}

const leaning = (reading: CameraReading) => reading.kind === 'face' ? reading.tilt / chooseAt : 0;
const fingersUp = (reading: CameraReading) => reading.kind === 'hand' ? reading.up : 0;
const openHand: CameraStep = { title: 'Mostre a mão aberta', tip: 'A uns dois palmos da câmera, com a luz na sua frente.', shows: 'open', hold: 700, done: reading => fingersUp(reading) >= 4 };

const byFingers: CameraUse = {
  tracker: 'hand', offer: 'Responda mostrando os dedos.',
  how: 'Um dedo escolhe a resposta 1, dois dedos a resposta 2, e assim por diante.',
  shown: [{ gesture: 'one', means: '1' }, { gesture: 'two', means: '2' }, { gesture: 'three', means: '3' }],
  steps: () => [openHand, { title: 'Agora mostre dois dedos', tip: 'É assim que se escolhe a resposta 2.', shows: 'two', hold: 700, done: reading => fingersUp(reading) === 2 }],
};

/** The games that can also be played in front of the camera, for the same points, each with a gesture of its own. */
export const cameraUses: Partial<Record<GamificationGameType, CameraUse>> = {
  Quiz: byFingers,
  Scenario: byFingers,
  SafeOrRisky: {
    tracker: 'face', offer: 'Responda inclinando a cabeça.',
    how: 'Incline para a direita se for seguro e para a esquerda se for arriscado.',
    shown: [{ gesture: 'left', means: 'Arriscado', tone: 'bad' }, { gesture: 'right', means: 'Seguro', tone: 'good' }],
    steps: () => [
      { title: 'Olhe para a tela', tip: 'O rosto inteiro no quadro, com a luz na sua frente.', shows: 'straight', hold: 700, done: reading => Math.abs(leaning(reading)) < 0.75 },
      { title: 'Incline a cabeça para a direita', tip: 'É assim que se responde que é seguro.', shows: 'right', hold: 450, done: reading => leaning(reading) > 1 },
      { title: 'Agora para a esquerda', tip: 'É assim que se responde que é arriscado.', shows: 'left', hold: 450, done: reading => leaning(reading) < -1 },
    ],
  },
  RiskCut: {
    tracker: 'hand', offer: 'Corte os riscos com a mão, no ar.',
    how: 'Passe a mão depressa na frente da câmera para cortar. Para deixar passar, é só esperar.',
    shown: [{ gesture: 'swing', means: 'Cortar' }],
    steps: () => {
      const swing = createSwing();
      return [openHand, { title: 'Agora corte o ar', tip: 'Passe a mão depressa, de um lado para o outro.', shows: 'swing', hold: 0, done: (reading, now) => reading.kind === 'hand' && !!swing(reading.finger, now) }];
    },
  },
};
