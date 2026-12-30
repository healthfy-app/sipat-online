import { useEffect, useRef, useState } from 'react';
import type { CameraReading, CameraSession } from './readings';

/** Calls `listener` with each reading of the camera, the last one given; nothing where the game is played by touch. */
export function useReadings(camera: CameraSession | null, listener: (reading: CameraReading | null, now: number) => void) {
  const latest = useRef(listener);
  latest.current = listener;
  useEffect(() => camera?.subscribe((reading, now) => latest.current(reading, now)), [camera]);
}

/** For how long the camera may see nobody before the game says so. A hand rests while its owner reads; a face does not leave. */
const patience = { face: 1200, hand: 4000 } as const;

/** Whether the camera lost the person: the game says what to do, and never charges for it. */
export function useMissing(camera: CameraSession | null) {
  const [missing, setMissing] = useState(false);
  useEffect(() => {
    if (!camera) return;
    const timer = window.setInterval(() => setMissing(camera.missing() > patience[camera.kind]), 300);
    return () => { window.clearInterval(timer); setMissing(false); };
  }, [camera]);
  return missing;
}
