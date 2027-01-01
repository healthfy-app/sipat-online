import { useEffect, useMemo, useRef } from 'react';
import { useLocation, useNavigate } from 'react-router-dom';
import { stepsOf, withSteps, type DrillStep } from './drillSteps';

/** What is open beside the page, step by step, and the ways to go on, to go back one step and to close it all. */
export interface Drill {
  steps: readonly DrillStep[];
  open: (step: DrillStep) => void;
  back: () => void;
  close: () => void;
}

/**
 * The way from a number of the page to what is in it. It is kept in the address: the Back of the browser, and of the
 * phone, undoes one step at a time before it leaves the page; a reload keeps what was open; and it can be sent to someone.
 */
export function useDrill(): Drill {
  const { search, key, state } = useLocation();
  const navigate = useNavigate();
  const steps = useMemo(() => stepsOf(new URLSearchParams(search)), [search]);
  // how many of the steps were opened here, one entry of the history each; an address that came with them open has none
  const opened = (state as { drilled?: number } | null)?.drilled ?? 0;

  // going back in the history takes a moment, and a second click meanwhile would go back out of the page
  const leaving = useRef(false);
  useEffect(() => { leaving.current = false; }, [key]);

  const addressOf = (next: readonly DrillStep[]) => ({ search: withSteps(new URLSearchParams(search), next).toString() });
  const leave = (count: number) => {
    if (leaving.current) return;
    leaving.current = true;
    if (opened >= count) void navigate(-count);
    else void navigate(addressOf(steps.slice(0, -count)), { replace: true, state: { ...state, drilled: 0 } });
  };
  return {
    steps,
    open: step => void navigate(addressOf([...steps, step]), { state: { ...state, drilled: opened + 1 } }),
    back: () => leave(1),
    close: () => leave(steps.length),
  };
}
