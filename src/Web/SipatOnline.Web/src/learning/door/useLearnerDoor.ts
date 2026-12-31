import { createContext, useContext } from 'react';
import type { LearnerDoor } from './learnerDoor';
import { participantDoor } from './participantDoor';

/** The pages of the trainings are the participant's own, unless whoever opens them brings another door. */
export const LearnerDoorContext = createContext<LearnerDoor>(participantDoor);

export const useLearnerDoor = (): LearnerDoor => useContext(LearnerDoorContext);
