import { AnimationMixer } from 'three';
import type { BuddyBrand } from '@/branding';
import type { Framing } from './aim';
import { createBuddyActor } from './buddyActor';
import { createBuddyArrival } from './buddyArrival';
import { createBuddyGaze } from './buddyGaze';
import { createBuddyStage } from './buddyStage';
import { createCharacter, type Character } from '../body/character';
import { gather, type Dress } from '../pieces/dress';
import type { PlatformColors } from './platform';
import { addConfetti } from './stageConfetti';
import type { Look } from '../traits/fields';

/** The stage a character comes alive on (the character itself is in body/character.ts). */

export interface BuddyScene {
  /** another look, or the colours of another company: the character changes where it stands */
  wear(look: Look, brand: BuddyBrand): void;
  /** how near it is seen, and which side of it (in degrees) */
  show(framing: Framing, turn: number): void;
  /** a cheer with confetti */
  cheer(): void;
  dispose(): void;
}

interface SceneOptions {
  look: Look;
  brand: BuddyBrand;
  platform: PlatformColors;
  /**
   * The character stands still, as in a picture: where the company has the 3D off, and for who asked the device for less
   * motion. It is drawn only when something changes, and it neither waves, jumps nor cheers.
   */
  calm: boolean;
  framing: Framing;
  turn: number;
  onReady(): void;
  /** what the character is made of did not come: there will be no character on this stage */
  onFail(): void;
}

/** the moment of its rest a still character is at */
const restingAt = 0.6;

/** In milliseconds: a fast screen asks for more drawings than anybody sees, and some sixty a second are enough. */
const enough = 10.5;
/** Drawings further apart than this are late (a phone saving its battery takes 33 between them); so many of late ones, and the device does not keep up. */
const slow = 38;
const tooLate = 2000;

export function createBuddyScene(container: HTMLElement, { look, brand, platform, calm, framing, turn, onReady, onFail }: SceneOptions): BuddyScene {
  const stage = createBuddyStage(container, platform);
  const { stand, aim } = stage;
  const confetti = addConfetti(stage.scene);
  const actor = createBuddyActor(calm, confetti);
  const arrival = createBuddyArrival(stand, actor);
  const gaze = createBuddyGaze(stage.canvas, {
    calm,
    onTap: () => { if (!calm && arrival.settled) actor.tap(); },
    onTurn: () => { stage.stale = true; },
  });
  aim.frame(framing, true);
  gaze.face(turn);
  stand.rotation.y = gaze.yaw;

  let disposed = false;
  let character: Character | null = null;
  let mixer: AnimationMixer | null = null;
  // what was asked last is what it wears
  let wanted: Promise<Dress> = gather(look, brand);

  const arrive = (whole: Character) => {
    character = whole;
    stand.add(whole.model);
    const playing = mixer = new AnimationMixer(whole.model);
    whole.clips.forEach(clip => { actor.actions[clip.name] = playing.clipAction(clip); });
    playing.addEventListener('finished', event => actor.finished(event.action));
    if (calm) {
      actor.play('Idle');
      // standing still, the pose has to be already whole: past the fade that brings an animation in
      playing.update(restingAt);
      arrival.settle();
    } else {
      actor.play('Jump_Idle');
      playing.update(0.3);
      arrival.drop();
      arrival.whenSettled(actor.greet);
    }
    stage.stale = true;
    onReady();
  };
  const start = async () => {
    const [whole] = await Promise.all([createCharacter(), wanted]);
    // while it was coming, somebody may have chosen something else: it arrives already in what is wanted now
    for (let worn: Promise<Dress> | null = null; worn !== wanted;) { worn = wanted; whole.dress(await worn); }
    if (disposed) whole.dispose(); else arrive(whole);
  };
  start().catch((reason: unknown) => {
    if (disposed) return;
    console.warn('Personagem 3D não carregou.', reason);
    onFail();
  });

  let last = performance.now();
  actor.fidgetAt(last + 9000);
  let frame = 0;
  /** The character alive: its animation, its arrival, what it does while waiting and where its head looks. */
  const live = (whole: Character, playing: AnimationMixer, now: number, elapsed: number) => {
    gaze.release(whole.head);
    playing.update(elapsed);
    arrival.advance(now, Math.min(elapsed, 0.033));
    actor.wait(now, arrival.settled);
    gaze.turn(whole.head, elapsed);
    whole.blink(actor.lids(elapsed));
  };
  let late = 0;
  const keepUp = (gap: number) => {
    late = gap > slow ? late + Math.min(gap, 200) : Math.max(0, late - gap * 2);
    if (late < tooLate) return;
    late = 0;
    stage.ease();
  };
  const draw = (now: number) => {
    frame = requestAnimationFrame(draw);
    const gap = now - last;
    if (gap < enough) return;
    const elapsed = Math.min(gap / 1000, 0.05);
    last = now;
    if (!stage.seen() || (calm && !stage.stale)) return;
    stage.stale = false;
    if (!calm) keepUp(gap);
    if (!calm && character && mixer) live(character, mixer, now, elapsed);
    stand.rotation.y += (gaze.yaw - stand.rotation.y) * (calm || gaze.held ? 1 : Math.min(1, elapsed * 5));
    if (!calm) aim.advance(elapsed);
    confetti.fall(elapsed);
    stage.draw();
  };
  frame = requestAnimationFrame(draw);

  return {
    wear(next, company) {
      const coming = wanted = gather(next, company);
      coming.then(dress => {
        if (!character || disposed || coming !== wanted) return;
        character.dress(dress);
        stage.stale = true;
        // the pieces of a look that did not come leave it in the one before
      }, (reason: unknown) => console.warn('Uma peça do personagem não carregou.', reason));
      actor.pose(performance.now());
    },
    show(framing, turn) {
      aim.frame(framing, calm);
      gaze.face(turn);
      actor.pose(performance.now());
      stage.stale = true;
    },
    cheer: () => arrival.whenSettled(actor.cheer),
    dispose() {
      disposed = true;
      cancelAnimationFrame(frame);
      gaze.dispose();
      character?.dispose();
      stage.release();
    },
  };
}
