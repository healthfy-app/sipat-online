import { useRef } from 'react';
import { motion, useMotionValue } from 'motion/react';
import { Mirror } from '../camera/Mirror';
import type { CameraSession } from '../camera/readings';
import { createSmoother } from '../camera/steady';
import { createSwing } from '../camera/swing';
import { useReadings } from '../camera/useCamera';
import type { Point } from '../gameKit';
import type { useBlade } from './useBlade';

/** Where a point of the camera's picture falls on the page: the picture fills `box` like a poster, cut at the sides. */
function onPage({ videoWidth, videoHeight }: HTMLVideoElement, box: DOMRect, point: Point): Point {
  const scale = Math.max(box.width / (videoWidth || 640), box.height / (videoHeight || 480));
  const [width, height] = [(videoWidth || 640) * scale, (videoHeight || 480) * scale];
  return { x: box.left + (box.width - width) / 2 + point.x * width, y: box.top + (box.height - height) / 2 + point.y * height };
}

/** The person's own hand, seen by the camera: a light follows it, and when it goes fast it is the blade. */
export function HandInAir({ camera, blade }: { camera: CameraSession; blade: Pick<ReturnType<typeof useBlade>, 'moveTo' | 'lift'> }) {
  const place = useRef<HTMLDivElement>(null);
  const [x, y, seen] = [useMotionValue(0), useMotionValue(0), useMotionValue(0)];
  const hand = useRef({ swing: createSwing(), x: createSmoother(), y: createSmoother() });
  useReadings(camera, (reading, now) => {
    const box = place.current?.getBoundingClientRect();
    seen.set(reading ? 1 : 0);
    if (reading?.kind !== 'hand' || !box) return;
    const at = onPage(camera.video, box, reading.finger);
    x.set(hand.current.x(at.x - box.left, now)); y.set(hand.current.y(at.y - box.top, now));
    const cut = hand.current.swing(reading.finger, now);
    if (cut) cut.forEach(point => blade.moveTo(onPage(camera.video, box, point))); else blade.lift();
  });
  return <div className="absolute inset-0" ref={place}>
    <Mirror camera={camera} notice="top" shade="bg-forest-deep/35" />
    <motion.span aria-hidden="true" className="absolute -top-5 -left-5 z-10 size-10 rounded-full border-3 border-signal bg-signal/25" style={{ x, y, opacity: seen }} />
  </div>;
}
