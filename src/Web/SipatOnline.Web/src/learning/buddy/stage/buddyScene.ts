import { AnimationMixer } from 'three';
import type { BuddyBrand } from '@/branding';
import type { Framing } from './aim';
import { createBuddyActor } from './buddyActor';
import { createBuddyArrival } from './buddyArrival';
import { createBuddyGaze } from './buddyGaze';
import { createBuddyStage } from './buddyStage';
import { createCharacter, type Character } from '../body/character';
import { isModest } from '../device';
import type { Dress } from '../pieces/dress';
import { takingPictures } from '../studio/photographer';
import type { Look } from '../traits/fields';
import { createPace } from './pace';
import type { PlatformColors } from './platform';
import { addConfetti } from './stageConfetti';
import { createWardrobe } from './wardrobe';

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
  /** it sits down on its platform after a while with nothing to do */
  sits: boolean;
  framing: Framing;
  turn: number;
  onReady(): void;
  /** what the character is made of did not come: there will be no character on this stage */
  onFail(): void;
}

/** the moment of its rest a still character is at */
const restingAt = 0.6;

export function createBuddyScene(container: HTMLElement, { look, brand, platform, calm, sits, framing, turn, onReady, onFail }: SceneOptions): BuddyScene {
  const stage = createBuddyStage(container, platform);
  const { stand, aim } = stage;
  const confetti = addConfetti(stage.scene);
  const actor = createBuddyActor({ calm, sits }, confetti);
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
  let dress: Dress | null = null;
  let mixer: AnimationMixer | null = null;

  const arrive = (whole: Character) => {
    stand.add(whole.model);
    const playing = mixer = new AnimationMixer(whole.model);
    whole.clips.forEach(clip => { actor.actions[clip.name] = playing.clipAction(clip); });
    playing.addEventListener('finished', event => actor.finished(event.action));
    if (calm) {
      actor.play('Idle');
      // standing still, the pose has to be already whole: past the fade that brings an animation in
      playing.update(restingAt);
      whole.turnHands();
      arrival.settle();
    } else {
      actor.play('Jump_Idle');
      playing.update(0.3);
      arrival.drop();
      arrival.whenSettled(actor.greet);
    }
    onReady();
  };
  /** The character and what it wears come each in its own time: dressed, it arrives, and from then on it changes where it stands. */
  const put = () => {
    if (!character || !dress || disposed) return;
    character.dress(dress);
    if (!mixer) arrive(character);
    stage.stale = true;
  };
  const fail = (reason: unknown) => {
    if (disposed) return;
    console.warn('Personagem 3D não carregou.', reason);
    onFail();
  };
  const wardrobe = createWardrobe({ onDress(next) { dress = next; put(); }, onNothing: fail });
  void wardrobe.ask(look, brand);
  createCharacter({ fine: !isModest() }).then(async whole => {
    if (!disposed) await stage.prepare(whole.samples());
    if (disposed) { whole.dispose(); return; }
    character = whole;
    put();
  }).catch(fail);

  actor.fidgetAt(performance.now() + 9000);
  /** The character alive: its animation, its arrival, what it does while waiting and where its head looks. */
  const live = (whole: Character, playing: AnimationMixer, now: number, elapsed: number) => {
    gaze.release(whole.head);
    playing.update(elapsed);
    whole.turnHands();
    arrival.advance(now, Math.min(elapsed, 0.033));
    actor.wait(now, arrival.settled);
    gaze.turn(whole.head, elapsed);
    whole.blink(actor.lids(elapsed));
  };
  // a device that does not keep up gives up the triangles first, which cost it the most, and then some of the points
  const pace = createPace({ busy: takingPictures, onBehind: () => { if (!character?.ease()) stage.ease(); } });
  let frame = 0;
  const draw = (now: number) => {
    frame = requestAnimationFrame(draw);
    const gap = pace.due(now);
    if (!gap || !stage.seen() || (calm && !stage.stale)) return;
    const elapsed = Math.min(gap / 1000, 0.05);
    stage.stale = false;
    if (!calm) {
      pace.count(gap);
      if (character && mixer) live(character, mixer, now, elapsed);
      aim.advance(elapsed);
    }
    stand.rotation.y += (gaze.yaw - stand.rotation.y) * (calm || gaze.held ? 1 : Math.min(1, elapsed * 5));
    confetti.fall(elapsed);
    stage.draw();
  };
  frame = requestAnimationFrame(draw);

  return {
    wear(next, company) {
      void wardrobe.ask(next, company);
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
