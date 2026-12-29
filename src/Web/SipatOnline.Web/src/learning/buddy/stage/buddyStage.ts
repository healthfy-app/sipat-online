import { Group, Mesh, PCFShadowMap, PerspectiveCamera, Scene, WebGLRenderer, type DirectionalLight, type Object3D } from 'three';
import { createAim } from './aim';
import { contactShadow } from './contactShadow';
import { addPlatform, type PlatformColors } from './platform';
import { lightScene } from '../body/lighting';
import { readyToDraw } from '../body/readyToDraw';

/** Where the character stands: the canvas in its box, the light, the camera and the platform. */

/** how many points are drawn, across and down, for each point of the page: twice as many as an ordinary screen shows, so that no outline comes jagged */
const finest = 2;

/** the character casts a real shadow on its platform */
function castShadow(sun: DirectionalLight) {
  sun.castShadow = true;
  sun.shadow.mapSize.set(1024, 1024);
  sun.shadow.camera.left = -2.2;
  sun.shadow.camera.right = 2.2;
  sun.shadow.camera.top = 3;
  sun.shadow.camera.bottom = -2.2;
  sun.shadow.camera.far = 14;
  sun.shadow.bias = -0.002;
  sun.shadow.radius = 4;
  sun.shadow.intensity = 0.55;
}

export function createBuddyStage(container: HTMLElement, platform: PlatformColors) {
  let stale = true;
  const renderer = new WebGLRenderer({ antialias: true, alpha: true, powerPreference: 'low-power' });
  renderer.setPixelRatio(finest);
  renderer.shadowMap.enabled = true;
  renderer.shadowMap.type = PCFShadowMap;
  const canvas = renderer.domElement;
  // up and down is the page's; across turns the character
  canvas.style.cssText = 'display:block;width:100%;height:100%;touch-action:pan-y;cursor:grab';
  // the browser may take the graphics card away, and what was drawn goes with it
  canvas.addEventListener('webglcontextrestored', () => { stale = true; });
  container.appendChild(canvas);

  const scene = new Scene();
  const light = lightScene(renderer, scene);
  castShadow(light.sun);
  addPlatform(scene, platform);
  scene.add(contactShadow());

  const camera = new PerspectiveCamera(30, 1, 0.1, 40);
  const aim = createAim(camera);
  const stand = new Group();
  scene.add(stand);

  const resize = () => {
    const { clientWidth: wide, clientHeight: tall } = container;
    if (!wide || !tall) return;
    renderer.setSize(wide, tall, false);
    aim.fit(wide / tall);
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
    canvas, scene, stand, aim,
    seen: () => onScreen && !document.hidden,
    /** something changed that has not been drawn yet */
    get stale() { return stale; },
    set stale(value: boolean) { stale = value; },
    /** what is about to come on the stage, ready to be drawn */
    prepare: (coming: Object3D) => readyToDraw(renderer, coming, camera, scene),
    draw() { renderer.render(scene, camera); },
    /** fewer points, for a device that does not keep up */
    ease() {
      renderer.setPixelRatio(Math.max(1, renderer.getPixelRatio() * 0.7));
      stale = true;
    },
    release() {
      sizeWatch.disconnect();
      screenWatch.disconnect();
      scene.traverse(part => {
        if (!(part instanceof Mesh)) return;
        part.geometry.dispose();
        (Array.isArray(part.material) ? part.material : [part.material]).forEach(material => material.dispose());
      });
      light.dispose();
      renderer.dispose();
      // the browser only allows a few of these at once: this one is let go now, not when it remembers to
      renderer.forceContextLoss();
      canvas.remove();
    },
  };
}
