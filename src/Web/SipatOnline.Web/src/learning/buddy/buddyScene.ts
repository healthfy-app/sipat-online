import { AnimationMixer, type Object3D } from 'three';
import type { BuddyBrand } from '@/branding';
import { createBuddyActor, type BuddyCelebration } from './buddyActor';
import { createBuddyArrival } from './buddyArrival';
import { createBuddyGaze } from './buddyGaze';
import { createBuddyStage } from './buddyStage';
import type { BuddyParts } from './catalog';
import { loadCharacter, releaseCharacter, restingAt, toSize, type Character } from './character';
import { addConfetti } from './stageConfetti';

/** The stage a character of the library comes alive on (the character itself, and its light, are in character.ts). */

export type BuddyScene = {
  /** a wave, for an ordinary arrival */
  greet(): void;
  /** a cheer with confetti: one for a finished day, a longer one for the whole training */
  celebrate(kind: BuddyCelebration): void;
  /** how many markers of the platform are lit; only where the character stands on its platform */
  setDays(done: number): void;
  dispose(): void;
};

/**
 * With `calm` the character stands still: for who asked the device for less motion. It is drawn once and again only
 * when the box changes size, and it neither waves, jumps nor cheers.
 */
type BuddyOptions = {
  calm?: boolean;
  /** the character on its platform, with one marker for each day of the training */
  days?: { done: number; total: number };
  /** the character, as its parts of the library (see catalog.ts) */
  parts: BuddyParts;
  /** the colours of the platform, in place of the SIPAT green: its base and its rim (CSS hex) */
  platform?: { base: string; rim: string };
  /** the company the character is of: its colours go on the uniform and its logo on the hard hat or on the badge */
  brand?: BuddyBrand | null;
  /** its picture is already standing in its place: it comes on its feet, without the fall */
  standing?: boolean;
  /** the character's file did not come: there will be no character on this stage */
  onFail?: () => void;
};

export function createBuddyScene(container: HTMLElement, onReady: () => void,
  { calm = false, days, parts, platform, brand, standing = false, onFail }: BuddyOptions): BuddyScene {
  const stage = createBuddyStage(container, { calm, days, platform });
  const { canvas, scene, stand, markers } = stage;
  const confetti = addConfetti(scene);
  const actor = createBuddyActor(calm, confetti);
  const arrival = createBuddyArrival(stand, actor);
  const gaze = createBuddyGaze(canvas, calm);

  let mixer: AnimationMixer | null = null;
  let disposed = false;
  let headBone: Object3D | null = null;
  let character: Character | null = null;
  const arrive = (whole: Character) => {
    if (disposed) { releaseCharacter(whole); return; }
    character = whole;
    const { model, clips } = whole;
    toSize(model);
    stand.scale.setScalar(1);
    stand.add(model);
    stand.updateMatrixWorld(true);
    headBone = model.getObjectByName('head') ?? null;

    mixer = new AnimationMixer(model);
    clips.forEach(clip => { actor.actions[clip.name] = mixer!.clipAction(clip); });
    mixer.addEventListener('finished', event => actor.finished(event.action));
    if (calm || standing) {
      actor.play('Idle');
      // standing still, the pose has to be already whole: past the fade that brings an animation in
      mixer.update(restingAt);
      actor.fidgetAt(performance.now() + 7000);
      // over its picture it stays as the picture shows it until it is whole on the screen: only then it turns to the pointer
      gaze.followAfter(performance.now() + 900);
      arrival.settle();
    } else {
      actor.play('Jump_Idle');
      mixer.update(0.3);
      arrival.drop();
    }
    stage.stale = true;
    onReady();
  };
  void loadCharacter(parts, brand).then(arrive, () => { if (!disposed) onFail?.(); });

  const jump = () => { if (!calm && arrival.settled) actor.tap(); };
  canvas.addEventListener('click', jump);

  let last = performance.now();
  actor.fidgetAt(last + 9000);
  let frame = 0;
  /** The character alive: its animation, its arrival, what it does while waiting and where its head looks. */
  const animate = (playing: AnimationMixer, now: number, elapsed: number, step: number) => {
    gaze.release(headBone);
    playing.update(elapsed);
    arrival.advance(now, step);
    actor.wait(now, arrival.settled);
    gaze.turn(headBone, elapsed);
  };
  const draw = (now: number) => {
    frame = requestAnimationFrame(draw);
    const elapsed = Math.min((now - last) / 1000, 0.05);
    last = now;
    if (!stage.seen()) return;
    if (calm && !stage.stale && mixer) return;
    stage.stale = false;
    const step = Math.min(elapsed, 0.033);

    if (!calm && mixer) animate(mixer, now, elapsed, step);
    markers?.hop(step, now, !mixer);
    const turn = actor.turn(elapsed);
    if (turn) stand.rotation.y += turn;
    else stand.rotation.y += (gaze.yaw - stand.rotation.y) * Math.min(1, elapsed * 4);

    confetti.fall(elapsed);

    stage.renderer.render(scene, stage.camera);
  };
  frame = requestAnimationFrame(draw);

  return {
    greet: () => arrival.whenSettled(actor.greet),
    setDays(done) { markers?.paint(done, !calm); stage.stale = true; },
    celebrate: kind => arrival.whenSettled(() => actor.celebrate(kind)),
    dispose() {
      disposed = true;
      cancelAnimationFrame(frame);
      stage.unwatch();
      gaze.dispose();
      canvas.removeEventListener('click', jump);
      stage.release(character);
    },
  };
}
