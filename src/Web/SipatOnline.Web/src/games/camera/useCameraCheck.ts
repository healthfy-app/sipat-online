import { useEffect, useRef, useState } from 'react';
import { useMotionValue } from 'motion/react';
import { play } from '../sound';
import type { CameraUse } from './cameraUses';
import type { CameraSession } from './readings';
import { CameraError, openCamera, type CameraTrouble } from './session';

/** Fewer readings a second than this and the camera would fight the person instead of the game. */
const slowest = 5;
/** For how long it is measured, and how long what was done stays on the screen before the game, in milliseconds. */
const measuring = 3000;
const farewell = 700;

/**
 * Opens the camera and has the person try each step once, before anything counts; who has `practised` only does the first
 * one, to be seen. Until it is handed to the game, by `onReady`, the camera is closed here.
 */
export function useCameraCheck(use: CameraUse, practised: boolean, onReady: (camera: CameraSession) => void) {
  const [attempt, setAttempt] = useState(0);
  const [camera, setCamera] = useState<CameraSession | null>(null);
  const [stage, setStage] = useState<'asking' | 'loading' | 'trying' | 'ready'>('asking');
  const [trouble, setTrouble] = useState<CameraTrouble | 'slow' | null>(null);
  const [share, setShare] = useState(0);
  const [steps] = useState(() => practised ? use.steps().slice(0, 1) : use.steps());
  const [place, setPlace] = useState(0);
  const fill = useMotionValue(0);
  const ready = useRef(onReady);
  ready.current = onReady;

  useEffect(() => {
    const giving = new AbortController();
    let opened: CameraSession | null = null;
    let timer = 0;
    const fail = (reason: CameraTrouble | 'slow') => { opened?.close(); opened = null; setCamera(null); setTrouble(reason); };

    function tryOut(session: CameraSession) {
      let [step, full, readings] = [0, 0, 0];
      let began: number | null = null;
      let last = performance.now();
      const stop = session.subscribe((reading, now) => {
        began ??= now;
        readings++;
        const passed = Math.min(200, now - last);
        last = now;
        if (now - began > measuring && readings / ((now - began) / 1000) < slowest) { stop(); fail('slow'); return; }
        const { hold, done } = steps[step];
        full = reading && done(reading, now) ? full + (hold ? passed / hold : 1) : Math.max(0, full - passed / 1200);
        fill.set(Math.min(1, full));
        if (full < 1) return;
        play('hit');
        full = 0; step++;
        if (step < steps.length) { setPlace(step); return; }
        stop(); setStage('ready');
        // from here on, closing it is the game's business
        timer = window.setTimeout(() => { opened = null; ready.current(session); }, farewell);
      });
    }

    openCamera(use.tracker, { signal: giving.signal, onOpened: () => setStage('loading'), onProgress: setShare }).then(session => {
      if (giving.signal.aborted) { session.close(); return; }
      opened = session;
      setCamera(session); setStage('trying');
      tryOut(session);
    }).catch((failure: unknown) => { if (!giving.signal.aborted) fail(failure instanceof CameraError ? failure.trouble : 'failed'); });
    return () => { window.clearTimeout(timer); giving.abort(); opened?.close(); };
  }, [use, steps, fill, attempt]);

  const retry = () => { setTrouble(null); setStage('asking'); setShare(0); setPlace(0); setAttempt(attempt + 1); };
  return { camera, stage, trouble, share, step: steps[place], fill, retry };
}
