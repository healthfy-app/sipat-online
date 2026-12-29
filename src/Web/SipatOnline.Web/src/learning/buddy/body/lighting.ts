import { BackSide, Color, DirectionalLight, DoubleSide, Float32BufferAttribute, HemisphereLight, Mesh, MeshBasicMaterial, PlaneGeometry, PMREMGenerator, Scene, SphereGeometry, SRGBColorSpace, type WebGLRenderer } from 'three';
import { skyColors } from './skyColors';

/**
 * The light every character is seen in, alive or in its picture: that of a photographer's studio. A warm lamp, high and
 * from one side, gives it its form; what comes from above and from the floor fills the other side. The colours of
 * light.ts are worked out for it: who changes one has to look at the other.
 */

/** The studio itself, that nobody sees: its lamps are what a hard hat, a pair of glasses and the eyes reflect. */
function studioOf(renderer: WebGLRenderer) {
  const dome = new SphereGeometry(10, 16, 48);
  const [ceiling, wall, floor, mixed] = [skyColors.ceiling, skyColors.wall, skyColors.floor, skyColors.wall].map(color => new Color(color));
  const heights = dome.getAttribute('position');
  const painted: number[] = [];
  for (let at = 0; at < heights.count; at += 1) {
    const up = heights.getY(at) / 10;
    mixed.copy(wall).lerp(up >= 0 ? ceiling : floor, Math.min(1, Math.abs(up) * 1.4));
    painted.push(mixed.r, mixed.g, mixed.b);
  }
  dome.setAttribute('color', new Float32BufferAttribute(painted, 3));
  const paint = new MeshBasicMaterial({ vertexColors: true, side: BackSide });
  const room = new Scene();
  room.add(new Mesh(dome, paint));
  // where each lamp is, how wide and tall it is and how strong: the large one over the shoulder of who looks, a tall one behind on the other side, one above
  const pane = new PlaneGeometry(1, 1);
  const lamps = ([[-5, 5.2, 5.4, 4.6, 3.4, 9], [7, 2.6, -1.5, 1.6, 6.5, 6], [0.5, 8, 0.5, 6, 3, 3.2]] as const).map(([x, y, z, wide, tall, strong]) => {
    const lamp = new Mesh(pane, new MeshBasicMaterial({ color: new Color(skyColors.lamp).multiplyScalar(strong), side: DoubleSide }));
    lamp.position.set(x, y, z);
    lamp.lookAt(0, 0, 0);
    lamp.scale.set(wide, tall, 1);
    room.add(lamp);
    return lamp.material;
  });
  const generator = new PMREMGenerator(renderer);
  const seen = generator.fromScene(room, 0.03);
  generator.dispose();
  [dome, pane, paint, ...lamps].forEach(part => part.dispose());
  return seen;
}

/** What comes back is the sun, for the stage that wants it to cast shadows, and the way to give back what the light holds. */
export function lightScene(renderer: WebGLRenderer, scene: Scene): { sun: DirectionalLight; dispose(): void } {
  renderer.outputColorSpace = SRGBColorSpace;
  let studio = studioOf(renderer);
  scene.environment = studio.texture;
  // the browser may take the graphics card away and give it back empty: the studio is made again
  const again = () => { studio = studioOf(renderer); scene.environment = studio.texture; };
  renderer.domElement.addEventListener('webglcontextrestored', again);
  scene.add(new HemisphereLight(skyColors.above, skyColors.below, 0.86 * Math.PI));
  const sun = new DirectionalLight(skyColors.sun, 2.75 * Math.PI);
  sun.position.set(-3.3, 4.6, 4.3);
  scene.add(sun);
  return {
    sun,
    dispose() {
      renderer.domElement.removeEventListener('webglcontextrestored', again);
      studio.dispose();
    },
  };
}
