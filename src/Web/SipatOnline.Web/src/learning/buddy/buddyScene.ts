import {
  ACESFilmicToneMapping,
  AnimationMixer,
  BackSide,
  Box3,
  BoxGeometry,
  CanvasTexture,
  CylinderGeometry,
  DirectionalLight,
  DoubleSide,
  Group,
  HemisphereLight,
  LoopOnce,
  LoopRepeat,
  Mesh,
  MeshBasicMaterial,
  MeshStandardMaterial,
  PerspectiveCamera,
  PlaneGeometry,
  PMREMGenerator,
  Scene,
  SphereGeometry,
  SRGBColorSpace,
  TextureLoader,
  TorusGeometry,
  Vector3,
  WebGLRenderer,
  type AnimationAction,
} from 'three';
import { GLTFLoader } from 'three/examples/jsm/loaders/GLTFLoader.js';
import modelUrl from './buddy.glb?url';
import textureUrl from './buddy.png?url';

/** Character and animations: KayKit Adventurers by Kay Lousberg, CC0 (see LICENSE-KayKit.txt). The hard hat is built here. */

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

const colors = { deep: 0x0b241f, action: 0x0f7a3d, mint: 0x7fe0a6, gold: 0xffd166, white: 0xffffff };
const height = 2;
const restYaw = -0.32;

function hardHat(radius: number) {
  const shell = new MeshStandardMaterial({ color: 0xf7a600, roughness: 0.3, metalness: 0, envMapIntensity: 0.6 });
  const stripe = new MeshStandardMaterial({ color: colors.white, roughness: 0.4, metalness: 0 });
  const hat = new Group();
  const dome = new Mesh(new SphereGeometry(1, 32, 16, 0, Math.PI * 2, 0, Math.PI / 2), shell);
  dome.scale.y = 0.92;
  hat.add(dome);
  const band = new Mesh(new CylinderGeometry(1.04, 1.04, 0.1, 40), shell);
  band.position.y = 0.03;
  hat.add(band);
  const brim = new Mesh(new CylinderGeometry(1.08, 1.08, 0.07, 40), shell);
  brim.position.set(0, 0.01, 0.2);
  brim.scale.z = 1.12;
  hat.add(brim);
  // the ridge follows the dome from front to back, half sunk into it
  const ridge = new Mesh(new TorusGeometry(1, 0.07, 8, 32, Math.PI), stripe);
  ridge.rotation.y = Math.PI / 2;
  ridge.scale.y = 0.92;
  hat.add(ridge);
  hat.scale.setScalar(radius);
  return hat;
}

function contactShadow() {
  const canvas = document.createElement('canvas');
  canvas.width = canvas.height = 128;
  const context = canvas.getContext('2d');
  if (context) {
    const gradient = context.createRadialGradient(64, 64, 4, 64, 64, 62);
    gradient.addColorStop(0, 'rgba(0,0,0,0.5)');
    gradient.addColorStop(0.5, 'rgba(0,0,0,0.2)');
    gradient.addColorStop(1, 'rgba(0,0,0,0)');
    context.fillStyle = gradient;
    context.fillRect(0, 0, 128, 128);
  }
  const shadow = new Mesh(new PlaneGeometry(1.7, 1.7),
    new MeshBasicMaterial({ map: new CanvasTexture(canvas), transparent: true, depthWrite: false, toneMapped: false }));
  shadow.rotation.x = -Math.PI / 2;
  shadow.position.y = 0.004;
  return shadow;
}

/** A small studio around the character: it becomes the soft light and the reflection on the hard hat. */
function studioLight(renderer: WebGLRenderer) {
  const studio = new Scene();
  studio.add(new Mesh(new SphereGeometry(12, 24, 12), new MeshBasicMaterial({ color: 0x3d5249, side: BackSide })));
  const panel = (color: number, x: number, y: number, z: number, size: number) => {
    const box = new Mesh(new BoxGeometry(size, size, size), new MeshBasicMaterial({ color }));
    box.position.set(x, y, z);
    studio.add(box);
  };
  panel(0xdddddd, 0, 9, 0, 5);
  panel(0xfff1cc, 8, 3, 6, 4);
  panel(colors.mint, -8, 2, -6, 4);
  panel(0x12332c, 0, -9, 0, 12);
  const generator = new PMREMGenerator(renderer);
  const texture = generator.fromScene(studio, 0.04).texture;
  generator.dispose();
  return texture;
}

/**
 * With `calm` the character stands still: for who asked the device for less motion. It is drawn once and again only
 * when the box changes size, and it neither waves, jumps nor cheers.
 */
export type BuddyOptions = {
  calm?: boolean;
  /** the character on its platform, with one marker for each day of the training */
  days?: { done: number; total: number };
};

export function createBuddyScene(container: HTMLElement, onReady: () => void, { calm = false, days }: BuddyOptions = {}): BuddyScene {
  let stale = true;
  const renderer = new WebGLRenderer({ antialias: true, alpha: true, powerPreference: 'low-power' });
  renderer.setPixelRatio(Math.min(window.devicePixelRatio || 1, 2));
  renderer.outputColorSpace = SRGBColorSpace;
  renderer.toneMapping = ACESFilmicToneMapping;
  renderer.toneMappingExposure = 0.95;
  const canvas = renderer.domElement;
  canvas.style.cssText = `display:block;width:100%;height:100%;touch-action:manipulation;cursor:${calm ? 'default' : 'pointer'}`;
  container.appendChild(canvas);

  const scene = new Scene();
  scene.environment = studioLight(renderer);
  scene.add(new HemisphereLight(0xffffff, 0x2a6b58, 0.8));
  const sun = new DirectionalLight(0xfff6e0, 2.8);
  sun.position.set(3, 6, 4);
  scene.add(sun);
  const rim = new DirectionalLight(colors.mint, 3);
  rim.position.set(-3, 3, -5);
  scene.add(rim);
  // the platform: a white round card with a mint edge and one marker for each day, lit as the days are done
  const markers: { part: Mesh; paint: MeshStandardMaterial; size: number; speed: number }[] = [];
  const paintMarkers = (done: number, pop: boolean) => markers.forEach((marker, index) => {
    const lit = index < done;
    if (pop && lit && marker.paint.color.getHex() !== colors.gold) marker.speed += 9;
    marker.paint.color.set(lit ? colors.gold : 0xcfd8d4);
    marker.paint.emissive.set(lit ? 0x5a4300 : 0x000000);
  });
  if (days) {
    const top = new Mesh(new CylinderGeometry(1.3, 1.2, 0.26, 56), new MeshStandardMaterial({ color: colors.white, roughness: 0.85, metalness: 0 }));
    top.position.y = -0.13;
    scene.add(top);
    const base = new Mesh(new CylinderGeometry(1.45, 1.35, 0.16, 56), new MeshStandardMaterial({ color: colors.action, roughness: 0.7, metalness: 0 }));
    base.position.y = -0.34;
    scene.add(base);
    const edge = new Mesh(new TorusGeometry(1.3, 0.035, 10, 72), new MeshStandardMaterial({ color: colors.mint, roughness: 0.5, metalness: 0 }));
    edge.rotation.x = Math.PI / 2;
    scene.add(edge);
    const count = days.total >= 1 && days.total <= 7 ? days.total : 0;
    for (let index = 0; index < count; index += 1) {
      const angle = (index - (count - 1) / 2) * 0.4;
      const paint = new MeshStandardMaterial({ color: 0xcfd8d4, roughness: 0.6, metalness: 0 });
      const part = new Mesh(new CylinderGeometry(0.11, 0.11, 0.05, 24), paint);
      part.position.set(Math.sin(angle) * 1.02, 0.025, Math.cos(angle) * 1.02);
      scene.add(part);
      markers.push({ part, paint, size: 1, speed: 0 });
    }
    paintMarkers(days.done, false);
  }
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

  const play = (name: string, repeats = 0) => {
    const action = actions[name];
    if (!action) return;
    action.reset();
    if (repeats) { action.setLoop(repeats === 1 ? LoopOnce : LoopRepeat, repeats); action.clampWhenFinished = true; }
    action.fadeIn(0.18).play();
    if (current && current !== action) current.fadeOut(0.18);
    current = action;
  };
  const idle = () => current === actions.Idle;

  // confetti in the colors of the app
  const confettiShape = new PlaneGeometry(0.09, 0.05);
  const confettiColors = [colors.mint, colors.gold, colors.white, colors.gold];
  const confetti = Array.from({ length: 70 }, (_, index) => {
    const piece = new Mesh(confettiShape, new MeshBasicMaterial({ color: confettiColors[index % confettiColors.length], side: DoubleSide, transparent: true }));
    piece.visible = false;
    scene.add(piece);
    return { piece, speed: new Vector3(), turn: new Vector3(), life: 0 };
  });
  const burst = (power: number) => confetti.forEach(item => {
    item.piece.visible = true;
    item.piece.position.set((Math.random() - 0.5) * 0.3, height + 0.1, (Math.random() - 0.5) * 0.3);
    const angle = Math.random() * Math.PI * 2;
    const push = (0.5 + Math.random() * 1.3) * power;
    item.speed.set(Math.cos(angle) * push, (1.6 + Math.random() * 2.2) * power, Math.sin(angle) * push * 0.6);
    item.turn.set(Math.random() * 10 - 5, Math.random() * 10 - 5, Math.random() * 10 - 5);
    item.life = 1.5 + Math.random() * 0.8;
    (item.piece.material as MeshBasicMaterial).opacity = 1;
  });

  let turns = 0;
  const greet = () => { if (!calm) play('Interact', 1); };
  const celebrate = (kind: BuddyCelebration) => {
    if (calm) return;
    play('Cheer', kind === 'all' ? 3 : 1);
    burst(kind === 'all' ? 1.25 : 1);
    if (kind === 'all') turns = Math.PI * 2;
  };
  // what is asked before the character has loaded happens as soon as it arrives
  const whenLoaded = (act: () => void) => { if (mixer) act(); else pending = act; };

  const texture = new TextureLoader().load(textureUrl, () => { stale = true; });
  texture.flipY = false;
  texture.colorSpace = SRGBColorSpace;

  new GLTFLoader().load(modelUrl, gltf => {
    if (disposed) return;
    const model = gltf.scene;
    model.traverse(part => {
      if (!(part instanceof Mesh)) return;
      part.frustumCulled = false;
      const material = part.material as MeshStandardMaterial;
      material.map = texture;
      material.roughness = 0.72;
      material.metalness = 0;
      material.envMapIntensity = 0.7;
      material.needsUpdate = true;
    });

    const box = new Box3().setFromObject(model);
    const scale = height / (box.max.y - box.min.y);
    model.scale.setScalar(scale);
    model.position.y = -box.min.y * scale;
    stand.scale.setScalar(1);
    stand.add(model);
    stand.updateMatrixWorld(true);

    // the hard hat rides the head bone, so it follows every animation
    const head = model.getObjectByName('Rogue_Head');
    const headBone = model.getObjectByName('head');
    if (head && headBone) {
      const headBox = new Box3().setFromObject(head);
      const size = headBox.getSize(new Vector3());
      const center = headBox.getCenter(new Vector3());
      const radius = Math.max(size.x, size.z) * 0.5 * 0.92;
      const hat = hardHat(radius);
      hat.position.set(center.x, headBox.max.y - radius * 0.7, center.z);
      hat.rotation.y = stand.rotation.y;
      scene.add(hat);
      hat.updateMatrixWorld(true);
      headBone.attach(hat);
    }
    stand.scale.setScalar(0.001);

    mixer = new AnimationMixer(model);
    gltf.animations.forEach(clip => { actions[clip.name] = mixer!.clipAction(clip); });
    mixer.addEventListener('finished', () => play('Idle'));
    play('Idle');
    // standing still, the pose has to be already whole: past the fade that brings an animation in
    mixer.update(calm ? 0.6 : 0);
    arrived = calm ? -1000 : performance.now();
    stale = true;
    if (pending) { pending(); pending = null; }
    onReady();
  });

  // a tap makes it jump
  const jump = () => { if (!calm && idle()) play('Jump_Full_Short', 1); };
  canvas.addEventListener('click', jump);

  // on a computer it turns a little toward the pointer
  let lookYaw = restYaw;
  const look = (event: PointerEvent) => {
    if (calm || event.pointerType !== 'mouse') return;
    const bounds = canvas.getBoundingClientRect();
    const offset = (event.clientX - (bounds.left + bounds.width / 2)) / 500;
    lookYaw = Math.max(-0.75, Math.min(0.75, offset));
  };
  window.addEventListener('pointermove', look, { passive: true });

  const resize = () => {
    const width = container.clientWidth;
    const tall = container.clientHeight;
    if (!width || !tall) return;
    renderer.setSize(width, tall, false);
    camera.aspect = width / tall;
    // room above the head for the jump and the confetti, on any shape of box
    const half = Math.tan((camera.fov * Math.PI) / 360);
    const fitHeight = (height * (days ? 1.72 : 1.3)) / (2 * half);
    const fitWidth = (days ? 3.1 : height * 0.95) / (2 * half * camera.aspect);
    camera.position.set(0, height * (days ? 0.95 : 0.72), Math.max(fitHeight, fitWidth));
    camera.lookAt(0, height * (days ? 0.47 : 0.64), 0);
    camera.updateProjectionMatrix();
    stale = true;
  };
  const sizeWatch = new ResizeObserver(resize);
  sizeWatch.observe(container);
  resize();

  // nothing is drawn while the card is off the screen or the tab is in the background
  let onScreen = true;
  const screenWatch = new IntersectionObserver(entries => { onScreen = entries[entries.length - 1].isIntersecting; });
  screenWatch.observe(container);

  let arrived = 0;
  let last = performance.now();
  let nextFidget = last + 9000;
  let frame = 0;
  const draw = (now: number) => {
    frame = requestAnimationFrame(draw);
    const elapsed = Math.min((now - last) / 1000, 0.05);
    last = now;
    if (!onScreen || document.hidden) return;
    if (calm && !stale) return;
    stale = false;

    if (!calm) mixer?.update(elapsed);
    if (mixer) {
      // arrival: grows with a small overshoot
      const t = Math.min(1, (now - arrived) / 520);
      const back = 1.6;
      stand.scale.setScalar(Math.max(0.001, 1 + (back + 1) * (t - 1) ** 3 + back * (t - 1) ** 2));
      if (idle() && now > nextFidget) { greet(); nextFidget = now + 11000 + Math.random() * 6000; }
    }
    // a marker gives a little hop when it lights
    markers.forEach(marker => {
      marker.speed += (-160 * (marker.size - 1) - 9 * marker.speed) * Math.min(elapsed, 0.033);
      marker.size += marker.speed * Math.min(elapsed, 0.033);
      marker.part.scale.set(marker.size, 1 + (marker.size - 1) * 3, marker.size);
    });
    if (turns > 0.001) {
      const step = Math.min(turns, elapsed * 5);
      turns -= step;
      stand.rotation.y += step;
    } else {
      stand.rotation.y += (lookYaw - stand.rotation.y) * Math.min(1, elapsed * 4);
    }

    confetti.forEach(item => {
      if (item.life <= 0) return;
      item.life -= elapsed;
      item.speed.y -= 6 * elapsed;
      item.speed.multiplyScalar(1 - 1.2 * elapsed);
      item.piece.position.addScaledVector(item.speed, elapsed);
      item.piece.rotation.x += item.turn.x * elapsed;
      item.piece.rotation.y += item.turn.y * elapsed;
      item.piece.rotation.z += item.turn.z * elapsed;
      (item.piece.material as MeshBasicMaterial).opacity = Math.min(1, item.life * 2);
      if (item.life <= 0) item.piece.visible = false;
    });

    renderer.render(scene, camera);
  };
  frame = requestAnimationFrame(draw);

  return {
    greet: () => whenLoaded(greet),
    setDays(done) { paintMarkers(done, !calm); stale = true; },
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
      texture.dispose();
      scene.environment?.dispose();
      renderer.dispose();
      canvas.remove();
    },
  };
}
