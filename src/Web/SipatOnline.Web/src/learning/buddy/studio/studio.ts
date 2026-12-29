import { AnimationMixer, OrthographicCamera, Scene, WebGLRenderer } from 'three';
import { createCharacter } from '../body/character';
import { lightScene } from '../body/lighting';
import { doneDrawing, readyToDraw } from '../body/readyToDraw';
import type { Dress } from '../pieces/dress';
import type { Shot } from '../shots';

/** Where the pictures are taken: a camera nobody sees, its light, and one character that changes clothes for each. */

/** a picture is taken larger than it is seen, so that nothing on it has a jagged edge */
const finer = 2;

export type Studio = Awaited<ReturnType<typeof openStudio>>;

/** It opens for the picture of `first`, which it draws once with nobody seeing: from then on every picture is quick. */
export async function openStudio(first: Dress) {
  const character = await createCharacter({ fine: false });
  const renderer = new WebGLRenderer({ antialias: true, alpha: true, powerPreference: 'low-power' });
  renderer.setPixelRatio(1);
  const scene = new Scene();
  const light = lightScene(renderer, scene);
  const camera = new OrthographicCamera(-1, 1, 1, -1, 0.1, 20);
  const { model, clips } = character;
  model.scale.setScalar(1);
  scene.add(model);
  // standing as on the stage, at the first moment of its rest
  const mixer = new AnimationMixer(model);
  const rest = clips.find(clip => clip.name === 'Idle');
  if (rest) mixer.clipAction(rest).play();
  mixer.update(0);
  character.turnHands();
  await readyToDraw(renderer, character.samples(), camera, scene);
  character.dress(first);
  renderer.render(scene, camera);
  await doneDrawing(renderer);

  return {
    take(canvas: HTMLCanvasElement, { turn, middle: [across, up, near], tall }: Shot, dress: Dress): boolean {
      const context = canvas.getContext('2d');
      if (!context) return false;
      const { width, height } = canvas;
      character.dress(dress);
      const angle = model.rotation.y = (turn * Math.PI) / 180;
      camera.top = tall / 2;
      camera.bottom = -camera.top;
      camera.right = camera.top * (width / height);
      camera.left = -camera.right;
      camera.position.set(across * Math.cos(angle) + near * Math.sin(angle), up, 6);
      camera.updateProjectionMatrix();
      if (renderer.domElement.width !== width * finer || renderer.domElement.height !== height * finer) renderer.setSize(width * finer, height * finer, false);
      renderer.render(scene, camera);
      if (renderer.getContext().isContextLost()) return false;
      context.clearRect(0, 0, width, height);
      context.imageSmoothingQuality = 'high';
      context.drawImage(renderer.domElement, 0, 0, width, height);
      return true;
    },
    lost: () => renderer.getContext().isContextLost(),
    close() {
      character.dispose();
      light.dispose();
      renderer.dispose();
      renderer.forceContextLoss();
    },
  };
}
