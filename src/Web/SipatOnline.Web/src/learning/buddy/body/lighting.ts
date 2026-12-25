import { AmbientLight, BackSide, Color, DirectionalLight, Float32BufferAttribute, Mesh, MeshBasicMaterial, PMREMGenerator, Scene, SphereGeometry, SRGBColorSpace, type WebGLRenderer } from 'three';
import { skyColors } from './skyColors';

/**
 * The light every character is seen in, alive or in its picture: clear, a little from one side, the same from
 * everywhere else. The colours of light.ts are worked out for it: who changes one has to look at the other.
 */

/** A sky that nobody sees: it is what a hard hat, a pair of glasses and the eyes reflect. */
function skyOf(renderer: WebGLRenderer) {
  const dome = new SphereGeometry(10, 16, 48);
  const [above, across, below, mixed] = [skyColors.above, skyColors.across, skyColors.below, skyColors.above].map(color => new Color(color));
  const heights = dome.getAttribute('position');
  const painted: number[] = [];
  for (let at = 0; at < heights.count; at += 1) {
    // from the horizon up it takes a while to turn blue; down, it is the ground at once
    const up = 1 - Math.acos(Math.max(-1, Math.min(1, heights.getY(at) / 10))) / (Math.PI / 2);
    mixed.copy(across).lerp(up >= 0 ? above : below, 1 - (1 - Math.abs(up)) ** (up >= 0 ? 6.7 : 50));
    painted.push(mixed.r, mixed.g, mixed.b);
  }
  dome.setAttribute('color', new Float32BufferAttribute(painted, 3));
  const paint = new MeshBasicMaterial({ vertexColors: true, side: BackSide });
  const sky = new Scene();
  sky.add(new Mesh(dome, paint));
  const generator = new PMREMGenerator(renderer);
  const seen = generator.fromScene(sky, 0.02);
  generator.dispose();
  dome.dispose();
  paint.dispose();
  return seen;
}

/** What comes back is the sun, for the stage that wants it to cast shadows, and the way to give back what the light holds. */
export function lightScene(renderer: WebGLRenderer, scene: Scene): { sun: DirectionalLight; dispose(): void } {
  renderer.outputColorSpace = SRGBColorSpace;
  let sky = skyOf(renderer);
  scene.environment = sky.texture;
  // the sky is kept by the graphics card alone: when the browser takes the card away and gives it back, there is none
  const again = () => { sky = skyOf(renderer); scene.environment = sky.texture; };
  renderer.domElement.addEventListener('webglcontextrestored', again);
  scene.add(new AmbientLight(skyColors.around, 0.75 * Math.PI));
  const sun = new DirectionalLight(skyColors.sun, 2 * Math.PI);
  sun.position.set(-2.5, 3.5, 4.5);
  scene.add(sun);
  return {
    sun,
    dispose() {
      renderer.domElement.removeEventListener('webglcontextrestored', again);
      sky.dispose();
    },
  };
}
