import { useCallback, useEffect, useRef, type PointerEvent } from 'react';
import { prefersReducedMotion } from '@/games/gameKit';

/** A hanging thing: it follows the finger and, let go, swings back until it rests. The numbers are a pendulum's. */
const PULL = 40;
const DRAG = 2.6;
const FURTHEST = 24;
/** The card turning to the pointer: quick to answer, no wobble. */
const TILT_PULL = 170;
const TILT_DRAG = 20;
const MOST_TILT = 7;

interface Spring { at: number; speed: number; to: number }
const rest = (): Spring => ({ at: 0, speed: 0, to: 0 });
const step = (spring: Spring, pull: number, drag: number, time: number) => {
  spring.speed += ((spring.to - spring.at) * pull - spring.speed * drag) * time;
  spring.at += spring.speed * time;
};
const still = (spring: Spring) => Math.abs(spring.speed) < 0.05 && Math.abs(spring.to - spring.at) < 0.02;
/** Past the end it goes on giving way, less and less, instead of stopping dead. */
const elastic = (angle: number) => Math.sign(angle) * (Math.abs(angle) <= FURTHEST ? Math.abs(angle) : FURTHEST + (Math.abs(angle) - FURTHEST) * 0.25);

/**
 * The badge as a thing that hangs: pulled sideways it swings from its strap, and under a mouse the card turns to it and
 * the light runs over the laminate. It moves nothing but transforms, only while there is something moving, and stays
 * still for who asked for less movement.
 */
export function useSwing() {
  const body = useRef<HTMLDivElement>(null);
  const card = useRef<HTMLDivElement>(null);
  const light = useRef<HTMLSpanElement>(null);
  const swing = useRef(rest());
  const turn = useRef({ x: rest(), y: rest() });
  const held = useRef<{ pointer: number; x: number; y: number; from: number; angle: number; time: number; speed: number } | null>(null);
  const frame = useRef(0);
  const last = useRef(0);

  const draw = useCallback(() => {
    if (body.current) body.current.style.transform = `rotate(${swing.current.at.toFixed(3)}deg)`;
    const { x, y } = turn.current;
    if (card.current) card.current.style.transform = `perspective(900px) rotateX(${x.at.toFixed(3)}deg) rotateY(${y.at.toFixed(3)}deg)`;
    if (light.current) light.current.style.transform = `translate(${(y.at * 4).toFixed(2)}%, ${(-x.at * 4).toFixed(2)}%)`;
  }, []);

  const run = useCallback(() => {
    if (frame.current || prefersReducedMotion()) return;
    last.current = performance.now();
    const loop = (now: number) => {
      // a tab that was asleep does not wake up throwing the badge across the screen
      const time = Math.min(0.032, (now - last.current) / 1000);
      last.current = now;
      if (!held.current) step(swing.current, PULL, DRAG, time);
      step(turn.current.x, TILT_PULL, TILT_DRAG, time);
      step(turn.current.y, TILT_PULL, TILT_DRAG, time);
      draw();
      frame.current = held.current || !still(swing.current) || !still(turn.current.x) || !still(turn.current.y) ? requestAnimationFrame(loop) : 0;
    };
    frame.current = requestAnimationFrame(loop);
  }, [draw]);
  useEffect(() => () => cancelAnimationFrame(frame.current), []);

  /** A push, from something that happened to the badge (it was stamped). */
  const push = useCallback((speed: number) => { swing.current.speed += speed; turn.current.x.speed += speed * 0.9; run(); }, [run]);

  const angleAt = (event: PointerEvent, x: number, y: number) => (-Math.atan2(event.clientX - x, Math.max(60, event.clientY - y)) * 180) / Math.PI;
  const press = (event: PointerEvent<HTMLDivElement>) => {
    if (prefersReducedMotion() || !body.current || (event.pointerType === 'mouse' && event.button !== 0)) return;
    const box = body.current.getBoundingClientRect();
    // the nail it hangs from: the top of the strap, where turning does not move it
    const x = box.left + box.width / 2 + Math.sin((swing.current.at * Math.PI) / 180) * (box.height / 2);
    const y = box.top;
    event.currentTarget.setPointerCapture?.(event.pointerId);
    held.current = { pointer: event.pointerId, x, y, from: angleAt(event, x, y), angle: swing.current.at, time: event.timeStamp, speed: 0 };
  };
  const move = (event: PointerEvent<HTMLDivElement>) => {
    const hold = held.current;
    if (hold && hold.pointer === event.pointerId) {
      const angle = elastic(hold.angle + angleAt(event, hold.x, hold.y) - hold.from);
      const time = Math.max(0.004, (event.timeStamp - hold.time) / 1000);
      hold.speed = hold.speed * 0.4 + ((angle - swing.current.at) / time) * 0.6;
      hold.time = event.timeStamp;
      swing.current.at = angle;
      run();
    }
    if (event.pointerType !== 'mouse' || !card.current || prefersReducedMotion()) return;
    const box = card.current.getBoundingClientRect();
    turn.current.x.to = -((event.clientY - box.top) / box.height - 0.5) * 2 * MOST_TILT;
    turn.current.y.to = ((event.clientX - box.left) / box.width - 0.5) * 2 * MOST_TILT;
    run();
  };
  const release = (event: PointerEvent<HTMLDivElement>) => {
    const hold = held.current;
    if (!hold || hold.pointer !== event.pointerId) return;
    held.current = null;
    // it goes on with the speed the hand gave it, if the hand was still moving
    swing.current.speed = event.timeStamp - hold.time < 80 ? Math.max(-260, Math.min(260, hold.speed)) : 0;
    run();
  };
  const leave = () => { turn.current.x.to = 0; turn.current.y.to = 0; run(); };

  return { body, card, light, push, hands: { onPointerDown: press, onPointerMove: move, onPointerUp: release, onPointerCancel: release, onPointerLeave: leave } };
}
