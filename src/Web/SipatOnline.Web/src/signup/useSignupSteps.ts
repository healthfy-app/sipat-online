import { useMemo, useRef } from 'react';
import { useLocation, useNavigate } from 'react-router-dom';
import type { SignupOpening } from '@/api';
import type { Draft } from './draft';
import { checkStep, stepsOf } from './signupSteps';

/** Which step of the form is on screen, and the way between them. */
export function useSignupSteps(opening: SignupOpening | null, draft: Draft) {
  const location = useLocation();
  const navigate = useNavigate();
  const steps = useMemo(() => (opening ? stepsOf(opening) : []), [opening]);
  // the step is in the browser's history: its back button goes back one step, and a reload stays where it was, never
  // past something still to fill in
  const asked = Math.max(0, Number((location.state as { step?: number } | null)?.step ?? 0) || 0);
  const reach = opening ? steps.findIndex(step => step === 'password' || Object.keys(checkStep(step, draft, opening)).length > 0) : 0;
  const index = Math.min(asked, reach);
  const step = steps[index];
  // which way the person is going, so the step comes from that side
  const seen = useRef(index);
  const direction = useRef<'next' | 'back'>('next');
  if (seen.current !== index) { direction.current = index > seen.current ? 'next' : 'back'; seen.current = index; }
  const go = (to: number, replace = false) => navigate({ pathname: location.pathname, hash: location.hash }, { state: { step: to }, replace });
  const back = () => {
    const past = (window.history.state as { idx?: number } | null)?.idx ?? 0;
    if (past > 0 && asked === index) navigate(-1); else go(Math.max(0, index - 1), true);
  };
  return { steps, index, step, direction: direction.current, go, back };
}
