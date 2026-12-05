import {
  ACESFilmicToneMapping,
  BackSide,
  Box3,
  BoxGeometry,
  CanvasTexture,
  DirectionalLight,
  HemisphereLight,
  ImageLoader,
  Matrix4,
  Mesh,
  MeshBasicMaterial,
  PMREMGenerator,
  Scene,
  SkinnedMesh,
  SphereGeometry,
  SRGBColorSpace,
  TextureLoader,
  type AnimationClip,
  type Material,
  type MeshStandardMaterial,
  type Object3D,
  type PerspectiveCamera,
  type Texture,
  type WebGLRenderer,
} from 'three';
import { GLTFLoader } from 'three/examples/jsm/loaders/GLTFLoader.js';
import type { BuddyBrand } from '@/branding';
import { loadLogo, logoPatch, paintPalette } from './brand';
import type { BuddyParts } from './catalog';
import { exposure } from './picture';

/**
 * A character of the library and the light it is seen in. The stage that shows it alive (buddyScene.ts) and the studio
 * that takes its pictures (studio.ts) both get them here, so a picture is the character exactly as it will stand:
 * when the 3D takes the picture's place, nothing on the screen changes but that it starts to move.
 *
 * Character and animations: KayKit Adventurers by Kay Lousberg, CC0 (see LICENSE-KayKit.txt).
 */

/** how tall a character stands, whatever its file says */
export const height = 2;
/** the moment of its rest a character is at when it takes its picture's place: the picture is taken at that moment */
export const restingAt = 0.6;
export const mint = 0x7fe0a6;
/** what is painted from the palette, and the patch the logo of the company goes on */
export const paletteMaterial = 'SIPAT Palette';
export const logoMaterial = 'SIPAT Logo';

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
  panel(mint, -8, 2, -6, 4);
  panel(0x12332c, 0, -9, 0, 12);
  const generator = new PMREMGenerator(renderer);
  const texture = generator.fromScene(studio, 0.04).texture;
  generator.dispose();
  studio.traverse(part => {
    if (!(part instanceof Mesh)) return;
    part.geometry.dispose();
    (part.material as Material).dispose();
  });
  return texture;
}

/** The light of every character. What comes back is the sun, for the stage that wants it to cast shadows. */
export function lightStage(renderer: WebGLRenderer, scene: Scene): DirectionalLight {
  renderer.outputColorSpace = SRGBColorSpace;
  renderer.toneMapping = ACESFilmicToneMapping;
  renderer.toneMappingExposure = exposure;
  scene.environment = studioLight(renderer);
  scene.add(new HemisphereLight(0xffffff, 0x2a6b58, 0.8));
  const sun = new DirectionalLight(0xfff6e0, 2.8);
  sun.position.set(3, 6, 4);
  scene.add(sun);
  const rim = new DirectionalLight(mint, 3);
  rim.position.set(-3, 3, -5);
  scene.add(rim);
  return sun;
}

/**
 * Where the camera stands for a box of this shape (its width over its height), with room above the head for the jump
 * and the confetti. On its platform the character is seen from a little higher, and the platform has to fit too.
 */
export function aimCamera(camera: PerspectiveCamera, shape: number, onPlatform: boolean) {
  camera.aspect = shape;
  const half = Math.tan((camera.fov * Math.PI) / 360);
  const fitHeight = (height * (onPlatform ? 1.64 : 1.3)) / (2 * half);
  const fitWidth = (onPlatform ? 3.1 : height * 0.95) / (2 * half * shape);
  camera.position.set(0, height * (onPlatform ? 0.82 : 0.72), Math.max(fitHeight, fitWidth));
  camera.lookAt(0, height * (onPlatform ? 0.44 : 0.64), 0);
  camera.updateProjectionMatrix();
}

/** The character at its size, with its feet on the ground. */
export function toSize(model: Object3D) {
  const box = new Box3().setFromObject(model);
  const scale = height / (box.max.y - box.min.y);
  model.scale.setScalar(scale);
  model.position.y = -box.min.y * scale;
}

export interface Character {
  model: Object3D;
  clips: AnimationClip[];
  /** what was drawn for it (its palette, its logo): to be let go with it */
  pictures: Texture[];
}

/** A picture as the parts of the library take it: they count from the top, and it is in the colours of the screen. */
export function asPicture<Kind extends Texture>(picture: Kind): Kind {
  picture.flipY = false;
  picture.colorSpace = SRGBColorSpace;
  return picture;
}

/**
 * A character of the library, put together from its parts, all asked for at once: the body brings the skeleton, the
 * head and the hard hat are hung on it, the animations move it and the palette paints it. Of a company, its uniform is
 * in the company's colours and its hard hat or its badge has the company's logo; of none, it keeps the colours of its
 * file and the patches of the logo stay out of sight.
 */
export async function loadCharacter(parts: BuddyParts, brand?: BuddyBrand | null): Promise<Character> {
  const loader = new GLTFLoader();
  const [[body, ...others], moves, palette, hair, logo] = await Promise.all([
    Promise.all(parts.meshes.map(url => loader.loadAsync(url))), loader.loadAsync(parts.moves), new TextureLoader().loadAsync(parts.palette),
    parts.hair ? new ImageLoader().loadAsync(parts.hair) : null, brand ? loadLogo(brand.logo) : null,
  ]);
  const skinned = (root: Object3D) => {
    const found: SkinnedMesh[] = [];
    root.traverse(part => { if (part instanceof SkinnedMesh) found.push(part); });
    return found;
  };
  const skeleton = skinned(body.scene)[0]?.skeleton;
  if (!skeleton) { palette.dispose(); throw new Error('A character with no skeleton.'); }
  const bound = new Matrix4();
  for (const other of others) for (const mesh of skinned(other.scene)) { body.scene.add(mesh); mesh.bind(skeleton, bound); }

  // the hair the person chose and the colours of the company: the palette is painted before the character wears it
  const painted = !!brand || !!hair;
  const colours = asPicture(painted ? new CanvasTexture(paintPalette(palette.image as HTMLImageElement, parts.paint, brand ?? null, hair)) : palette);
  if (painted) palette.dispose();
  const pictures: Texture[] = [colours];
  body.scene.traverse(part => {
    if (!(part instanceof Mesh)) return;
    part.frustumCulled = false;
    const material = part.material as MeshStandardMaterial;
    const patch = material.name === logoMaterial;
    // a patch casts no shadow: the clear part of the logo's picture would cast one too
    part.castShadow = !patch;
    if (patch) {
      // with no company there is nothing to put on it
      part.visible = !!brand;
      if (brand) {
        const sticker = asPicture(new CanvasTexture(logoPatch(logo, part.userData.logo === 'card' ? 'card' : 'sticker',
          typeof part.userData.aspect === 'number' ? part.userData.aspect : 1.6, brand)));
        sticker.anisotropy = 4;
        pictures.push(sticker);
        material.map = sticker;
      }
    // only what is painted from the palette takes it: the hard hat has colours of its own
    } else if (material.name === paletteMaterial) material.map = colours;
    material.roughness = 0.72;
    material.metalness = 0;
    material.envMapIntensity = 0.7;
    material.needsUpdate = true;
  });
  return { model: body.scene, clips: moves.animations, pictures };
}

/** Everything a character holds of the device, given back. */
export function releaseCharacter(character: Character) {
  character.model.traverse(part => {
    if (!(part instanceof Mesh)) return;
    part.geometry.dispose();
    (Array.isArray(part.material) ? part.material : [part.material]).forEach(material => material.dispose());
  });
  character.pictures.forEach(picture => picture.dispose());
}
