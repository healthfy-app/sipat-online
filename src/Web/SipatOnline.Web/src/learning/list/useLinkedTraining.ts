import { useEffect, useState } from 'react';
import { useLocation } from 'react-router-dom';
import { clearLinkedTraining, linkedTraining } from '@/trainings/trainingLink';
import { findTraining, type Training } from '@/learning/trainings';

/** The training a link asked for, when this session started from one, and whether this person does not have it. */
export function useLinkedTraining(trainings: Training[], isFresh: boolean) {
  const location = useLocation();
  const [linked] = useState(() => linkedTraining());
  const linkedTo = linked ? findTraining(linked, trainings) : undefined;
  // it is for a training this person does not have (ended, cancelled, another company's): said once
  const unavailable = (!!linked && isFresh && !linkedTo) || !!(location.state as { unavailable?: boolean } | null)?.unavailable;
  useEffect(() => { if (linked && (linkedTo || isFresh)) clearLinkedTraining(); }, [linked, linkedTo, isFresh]);
  return { linkedTo, unavailable };
}
