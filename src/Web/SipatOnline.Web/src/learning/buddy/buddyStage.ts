import { Group, Mesh, PerspectiveCamera, PCFShadowMap, Scene, WebGLRenderer, type DirectionalLight } from 'three';
import { aimCamera, lightStage, type Character } from './character';
import { contactShadow } from './contactShadow';
import { addPlatform } from './platform';

/** Where the character stands: the canvas in its box, the light, the camera and the platform. */

export const restYaw = 0;

/** on the platform the character casts a real shadow, as in the prototype */
function castShadow(sun: DirectionalLight) {
  sun.castShadow = true;
  sun.shadow.mapSize.set(1024, 1024);
  sun.shadow.camera.left = -2.2;
  sun.shadow.camera.right = 2.2;
  sun.shadow.camera.top = 3.4;
  sun.shadow.camera.bottom = -2.2;
  sun.shadow.bias = -0.002;
  sun.shadow.radius = 4;
}

export function createBuddyStage(container: HTMLElement, { calm, days, platform }: {
  calm: boolean;
  days?: { done: number; total: number };
  platform?: { base: string; rim: string };
}) {
  let stale = true;
  const renderer = new WebGLRenderer({ antialias: true, alpha: true, powerPreference: 'low-power' });
  renderer.setPixelRatio(Math.min(window.devicePixelRatio || 1, 2));
  // the small one, without the platform, keeps only the soft spot
  if (days) {
    renderer.shadowMap.enabled = true;
    renderer.shadowMap.type = PCFShadowMap;
  }
  const canvas = renderer.domElement;
  canvas.style.cssText = `display:block;width:100%;height:100%;touch-action:manipulation;cursor:${calm ? 'default' : 'pointer'}`;
  container.appendChild(canvas);

  const scene = new Scene();
  const sun = lightStage(renderer, scene);
  if (days) castShadow(sun);
  const markers = days ? addPlatform(scene, days, platform) : null;
  scene.add(contactShadow());

  const camera = new PerspectiveCamera(30, 1, 0.1, 40);
  const stand = new Group();
  stand.rotation.y = restYaw;
  stand.scale.setScalar(0.001);
  scene.add(stand);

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

  return {
    renderer, canvas, scene, camera, stand, markers,
    seen: () => onScreen && !document.hidden,
    /** something changed that has not been drawn yet */
    get stale() { return stale; },
    set stale(value: boolean) { stale = value; },
    unwatch() {
      sizeWatch.disconnect();
      screenWatch.disconnect();
    },
    release(character: Character | null) {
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
