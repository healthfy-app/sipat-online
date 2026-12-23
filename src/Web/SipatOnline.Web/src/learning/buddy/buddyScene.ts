import {
  AnimationMixer,
  Group,
  LoopOnce,
  LoopRepeat,
  Mesh,
  PerspectiveCamera,
  PCFShadowMap,
  Scene,
  WebGLRenderer,
  type AnimationAction,
  type Object3D,
} from 'three';
import type { BuddyBrand } from '@/branding';
import type { BuddyParts } from './catalog';
import { aimCamera, lightStage, loadCharacter, releaseCharacter, restingAt, toSize, type Character } from './character';
import { contactShadow } from './contactShadow';
import { addPlatform } from './platform';
import { addConfetti } from './stageConfetti';

/** The stage a character of the library comes alive on (the character itself, and its light, are in character.ts). */

export type BuddyCelebration = 'day' | 'all';
export type BuddyScene = {
  /** a wave, for an ordinary arrival */
  greet(): void;
  /** a cheer with confetti: one for a finished day, a longer one for the whole training */
  celebrate(kind: BuddyCelebration): void;
  /** how many markers of the platform are lit; only where the character stands on its platform */
  setDays(done: number): void;
  dispose(): void;
};

const restYaw = 0;
const dropHeight = 2.7;
const dropTime = 430;

/**
 * With `calm` the character stands still: for who asked the device for less motion. It is drawn once and again only
 * when the box changes size, and it neither waves, jumps nor cheers.
 */
export type BuddyOptions = {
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
  let stale = true;
  const renderer = new WebGLRenderer({ antialias: true, alpha: true, powerPreference: 'low-power' });
  renderer.setPixelRatio(Math.min(window.devicePixelRatio || 1, 2));
  // on the platform the character casts a real shadow, as in the prototype; the small one keeps only the soft spot
  if (days) {
    renderer.shadowMap.enabled = true;
    renderer.shadowMap.type = PCFShadowMap;
  }
  const canvas = renderer.domElement;
  canvas.style.cssText = `display:block;width:100%;height:100%;touch-action:manipulation;cursor:${calm ? 'default' : 'pointer'}`;
  container.appendChild(canvas);

  const scene = new Scene();
  const sun = lightStage(renderer, scene);
  if (days) {
    sun.castShadow = true;
    sun.shadow.mapSize.set(1024, 1024);
    sun.shadow.camera.left = -2.2;
    sun.shadow.camera.right = 2.2;
    sun.shadow.camera.top = 3.4;
    sun.shadow.camera.bottom = -2.2;
    sun.shadow.bias = -0.002;
    sun.shadow.radius = 4;
  }
  const markers = days ? addPlatform(scene, days, platform) : null;
  scene.add(contactShadow());

  const camera = new PerspectiveCamera(30, 1, 0.1, 40);
  const stand = new Group();
  stand.rotation.y = restYaw;
  stand.scale.setScalar(0.001);
  scene.add(stand);

  let mixer: AnimationMixer | null = null;
  const actions: Record<string, AnimationAction> = {};
  let current: AnimationAction | null = null;
  let pending: (() => void) | null = null;
  let disposed = false;
  let headBone: Object3D | null = null;
  // arriving: it falls onto the platform, lands, and only then waves or cheers
  let landing = false;
  let settled = false;
  let arrived = 0;
  let followFrom = 0;

  const play = (name: string, repeats = 0) => {
    const action = actions[name];
    if (!action) return;
    action.reset();
    if (repeats) { action.setLoop(repeats === 1 ? LoopOnce : LoopRepeat, repeats); action.clampWhenFinished = true; }
    action.fadeIn(0.25).play();
    if (current && current !== action) current.fadeOut(0.25);
    current = action;
  };
  const idle = () => current === actions.Idle;

  const confetti = addConfetti(scene);
  let turns = 0;
  // after a while with nothing to do it sits on the platform, and gets up when tapped or when there is something to cheer
  let sitting = false;
  let sitUntil = 0;
  let idleTurns = 0;
  const greet = () => { if (!calm) play('Interact', 1); };
  const fidget = () => play(Math.random() < 0.5 ? 'Interact' : 'Use_Item', 1);
  const sit = (now: number) => { sitting = true; sitUntil = now + 12000; play('Sit_Floor_Down', 1); };
  const standUp = () => { sitting = false; play('Sit_Floor_StandUp', 1); };
  const celebrate = (kind: BuddyCelebration) => {
    if (calm) return;
    sitting = false;
    play('Cheer', kind === 'all' ? 3 : 1);
    confetti.burst(kind === 'all' ? 1.25 : 1);
    if (kind === 'all') turns = Math.PI * 2;
  };
  // what is asked before the character has loaded happens as soon as it arrives
  const whenLoaded = (act: () => void) => { if (settled) act(); else pending = act; };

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
    clips.forEach(clip => { actions[clip.name] = mixer!.clipAction(clip); });
    // sitting down ends seated; everything else ends standing
    mixer.addEventListener('finished', event => play(sitting && event.action === actions.Sit_Floor_Down ? 'Sit_Floor_Idle' : 'Idle'));
    if (calm || standing) {
      play('Idle');
      // standing still, the pose has to be already whole: past the fade that brings an animation in
      mixer.update(restingAt);
      settled = true;
      nextFidget = performance.now() + 7000;
      // over its picture it stays as the picture shows it until it is whole on the screen: only then it turns to the pointer
      followFrom = performance.now() + 900;
      if (pending) { pending(); pending = null; }
    } else {
      // it arrives falling onto the platform, instead of showing up out of nothing
      play('Jump_Idle');
      mixer.update(0.3);
      stand.position.y = dropHeight;
      landing = true;
      arrived = performance.now();
    }
    stale = true;
    onReady();
  };
  void loadCharacter(parts, brand).then(arrive, () => { if (!disposed) onFail?.(); });

  // a tap makes it jump, or get up when it is sitting
  const jump = () => {
    if (calm || !settled) return;
    if (sitting) standUp();
    else if (idle()) play('Jump_Full_Short', 1);
  };
  canvas.addEventListener('click', jump);

  // on a computer the head follows the pointer and the body turns a little after it
  let lookYaw = restYaw;
  let lookHead = 0;
  const look = (event: PointerEvent) => {
    if (calm || event.pointerType !== 'mouse' || performance.now() < followFrom) return;
    const bounds = canvas.getBoundingClientRect();
    const across = (event.clientX - (bounds.left + bounds.width / 2)) / 500;
    lookYaw = Math.max(-0.35, Math.min(0.35, across * 0.45));
    lookHead = Math.max(-0.55, Math.min(0.55, across * 0.7));
  };
  window.addEventListener('pointermove', look, { passive: true });

  const resize = () => {
    const width = container.clientWidth;
    const tall = container.clientHeight;
    if (!width || !tall) return;
    renderer.setSize(width, tall, false);
    aimCamera(camera, width / tall, !!days);
    stale = true;
  };
  const sizeWatch = new ResizeObserver(resize);
  sizeWatch.observe(container);
  resize();

  // nothing is drawn while the card is off the screen or the tab is in the background
  let onScreen = true;
  const screenWatch = new IntersectionObserver(entries => { onScreen = entries[entries.length - 1].isIntersecting; });
  screenWatch.observe(container);

  let headTurn = 0;
  let headApplied = 0;
  let squash = 1;
  let give = 0;
  let landedAt = 0;
  let last = performance.now();
  let nextFidget = last + 9000;
  let frame = 0;
  const draw = (now: number) => {
    frame = requestAnimationFrame(draw);
    const elapsed = Math.min((now - last) / 1000, 0.05);
    last = now;
    if (!onScreen || document.hidden) return;
    if (calm && !stale && mixer) return;
    stale = false;
    const step = Math.min(elapsed, 0.033);

    if (!calm && mixer) {
      // the animation only rewrites a bone when its value changes, so the turn given to the head last frame is taken
      // back first: added again on top of it, the head would keep turning until it faced backwards
      if (headBone) headBone.rotation.y -= headApplied;
      mixer.update(elapsed);
      if (landing) {
        // the fall speeds up; on touching the platform it bends the knees and the body gives a little
        const t = (now - arrived) / dropTime;
        stand.position.y = t < 1 ? dropHeight * (1 - t * t) : 0;
        if (t >= 1) { landing = false; landedAt = now; give = -2.4; play('Jump_Land', 1); }
      } else if (!settled && now > landedAt + 420) {
        settled = true;
        nextFidget = now + 7000;
        if (pending) { pending(); pending = null; }
      }
      give += (-210 * (squash - 1) - 13 * give) * step;
      squash += give * step;
      stand.scale.set(1 / Math.sqrt(squash), squash, 1 / Math.sqrt(squash));

      // small things a person does while waiting: a gesture, a look at something in the hand, sitting for a while
      if (settled && idle() && now > nextFidget) {
        idleTurns += 1;
        if (idleTurns % 3 === 0) sit(now); else fidget();
        nextFidget = now + 8000 + Math.random() * 5000;
      }
      if (sitting && current === actions.Sit_Floor_Idle && now > sitUntil) { standUp(); nextFidget = now + 9000; }

      // the head goes first, on top of whatever the animation is doing
      if (headBone) {
        headTurn += (lookHead - headTurn) * Math.min(1, elapsed * 6);
        headBone.rotation.y += headTurn;
        headApplied = headTurn;
      }
    }
    markers?.hop(step, now, !mixer);
    if (turns > 0.001) {
      const turn = Math.min(turns, elapsed * 5);
      turns -= turn;
      stand.rotation.y += turn;
    } else {
      stand.rotation.y += (lookYaw - stand.rotation.y) * Math.min(1, elapsed * 4);
    }

    confetti.fall(elapsed);

    renderer.render(scene, camera);
  };
  frame = requestAnimationFrame(draw);

  return {
    greet: () => whenLoaded(greet),
    setDays(done) { markers?.paint(done, !calm); stale = true; },
    celebrate: kind => whenLoaded(() => celebrate(kind)),
    dispose() {
      disposed = true;
      cancelAnimationFrame(frame);
      sizeWatch.disconnect();
      screenWatch.disconnect();
      window.removeEventListener('pointermove', look);
      canvas.removeEventListener('click', jump);
      scene.traverse(part => {
        if (!(part instanceof Mesh)) return;
        part.geometry.dispose();
        (Array.isArray(part.material) ? part.material : [part.material]).forEach(material => material.dispose());
      });
      character?.pictures.forEach(picture => picture.dispose());
      scene.environment?.dispose();
      renderer.dispose();
      // changing characters builds a new scene: the browser only allows a few at once, so this one is let go now
      renderer.forceContextLoss();
      canvas.remove();
    },
  };
}
