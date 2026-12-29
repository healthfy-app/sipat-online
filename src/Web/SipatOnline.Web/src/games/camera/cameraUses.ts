import type { GamificationGameType } from '@/api';
import type { CameraReading, TrackerKind } from './readings';
import { createSwing } from './swing';
import { chooseAt } from './useHeadChoice';

/** Something to be done once in front of the camera before the game: what is asked, and whether it is being done. */
interface CameraStep {
  title: string; tip: string;
  /** For how long, in milliseconds. */
  hold: number;
  done: (reading: CameraReading, now: number) => boolean;
}

export interface CameraUse {
  tracker: TrackerKind;
  /** How the game is played with it, for who is deciding. */
  offer: string;
  steps: () => CameraStep[];
}

const leaning = (reading: CameraReading) => reading.kind === 'face' ? reading.tilt / chooseAt : 0;
const fingersUp = (reading: CameraReading) => reading.kind === 'hand' ? reading.up : 0;
const openHand: CameraStep = { title: 'Mostre a mão aberta', tip: 'A uns dois palmos da câmera, com a luz na sua frente.', hold: 700, done: reading => fingersUp(reading) >= 4 };

const byFingers: CameraUse = {
  tracker: 'hand', offer: 'Responda mostrando os dedos.',
  steps: () => [openHand, { title: 'Agora mostre dois dedos', tip: 'É assim que se escolhe a alternativa 2.', hold: 700, done: reading => fingersUp(reading) === 2 }],
};

/** The games that can also be played in front of the camera, for the same points, each with a gesture of its own. */
export const cameraUses: Partial<Record<GamificationGameType, CameraUse>> = {
  Quiz: byFingers,
  Scenario: byFingers,
  SafeOrRisky: {
    tracker: 'face', offer: 'Responda inclinando a cabeça.',
    steps: () => [
      { title: 'Olhe para a tela', tip: 'O rosto inteiro no quadro, com a luz na sua frente.', hold: 700, done: reading => Math.abs(leaning(reading)) < 0.75 },
      { title: 'Incline a cabeça para a direita', tip: 'É assim que se responde que é seguro.', hold: 450, done: reading => leaning(reading) > 1 },
      { title: 'Agora para a esquerda', tip: 'É assim que se responde que é arriscado.', hold: 450, done: reading => leaning(reading) < -1 },
    ],
  },
  RiskCut: {
    tracker: 'hand', offer: 'Corte os riscos com a mão, no ar.',
    steps: () => {
      const swing = createSwing();
      return [openHand, { title: 'Agora corte o ar', tip: 'Passe a mão depressa, de um lado para o outro.', hold: 0, done: (reading, now) => reading.kind === 'hand' && !!swing(reading.finger, now) }];
    },
  },
};
