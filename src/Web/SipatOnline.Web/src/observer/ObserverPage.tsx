import { useState } from 'react';
import { Outlet } from 'react-router-dom';
import { LearnerDoorContext } from '@/learning/door/useLearnerDoor';
import { createObserverDoor } from './observerDoor';

/** The pages of the trainings, as the people of the company have them, for the operation to go through. What is done in them lasts for the visit. */
export default function ObserverPage() {
  const [door] = useState(createObserverDoor);
  return <LearnerDoorContext.Provider value={door}><Outlet /></LearnerDoorContext.Provider>;
}
