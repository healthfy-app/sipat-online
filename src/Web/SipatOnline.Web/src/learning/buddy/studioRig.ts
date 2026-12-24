// The stage of the studio: the same camera and light as the app's, and what it takes to draw one part alone.

import { MeshBasicMaterial, NoBlending, NormalBlending, PerspectiveCamera, Scene, WebGLRenderer, type ColorSpace, type MeshStandardMaterial, type Texture, type ToneMapping } from 'three';
import { figureFrame, shots, type BuddyShot } from './catalog';
import { aimCamera, lightStage } from './character';

/** each point of a picture is the mean of this many by this many drawn */
const fine = 3;

export type Painted = MeshStandardMaterial | MeshBasicMaterial;

export function createStudioRig() {
  const renderer = new WebGLRenderer({ antialias: true, alpha: true, powerPreference: 'low-power' });
  renderer.setPixelRatio(1);
  const scene = new Scene();
  lightStage(renderer, scene);
  const camera = new PerspectiveCamera(30, 1, 0.1, 40);
  const gl = renderer.getContext();
  let frame = shots.corpo;
  let raw = new Uint8Array(0);

  const aim = (shot: BuddyShot) => {
    frame = shots[shot];
    renderer.setSize(frame.wide * fine, frame.tall * fine, false);
    raw = new Uint8Array(frame.wide * fine * frame.tall * fine * 4);
    // the stage's own camera, in a box as wide as it is tall; the picture is a part of what it sees
    aimCamera(camera, 1, true);
    const whole = frame.tall / figureFrame.tall;
    camera.setViewOffset(whole, whole, (whole - frame.wide) / 2, whole * figureFrame.top, frame.wide, frame.tall);
  };
  const light = (mapping: ToneMapping, space: ColorSpace) => { renderer.toneMapping = mapping; renderer.outputColorSpace = space; };
  /** What is on the stage, each point the mean of what was drawn for it: colours already times their cover, 0 to 255. */
  const shoot = () => {
    renderer.render(scene, camera);
    const wide = frame.wide * fine, tall = frame.tall * fine;
    gl.readPixels(0, 0, wide, tall, gl.RGBA, gl.UNSIGNED_BYTE, raw);
    const drawn = new Float32Array(frame.wide * frame.tall * 4);
    for (let y = 0; y < frame.tall; y += 1) for (let x = 0; x < frame.wide; x += 1) {
      let red = 0, green = 0, blue = 0, cover = 0;
      for (let down = 0; down < fine; down += 1) {
        // the device counts the rows from the bottom
        let at = ((tall - 1 - (y * fine + down)) * wide + x * fine) * 4;
        for (let across = 0; across < fine; across += 1, at += 4) { red += raw[at]; green += raw[at + 1]; blue += raw[at + 2]; cover += raw[at + 3]; }
      }
      const into = (y * frame.wide + x) * 4, share = 1 / (fine * fine);
      drawn[into] = red * share; drawn[into + 1] = green * share; drawn[into + 2] = blue * share; drawn[into + 3] = cover * share;
    }
    return drawn;
  };

  const used: Texture[] = [];
  const keep = <Kind extends Texture>(texture: Kind) => { used.push(texture); return texture; };
  /** Drawn alone: what its picture leaves clear is nothing on the stage, and still hides what is behind it. */
  const heldOut = (material: Painted, map?: Texture | null, opacity = 1) => {
    material.transparent = true;
    material.blending = NoBlending;
    material.premultipliedAlpha = true;
    material.depthWrite = true;
    material.opacity = opacity;
    if (map !== undefined) material.map = map;
    material.needsUpdate = true;
  };
  /** As the stage shows it. */
  const asShown = (material: Painted, map?: Texture | null, clear = false) => {
    material.transparent = clear;
    material.blending = NormalBlending;
    material.premultipliedAlpha = false;
    material.depthWrite = !clear;
    material.opacity = 1;
    if (map !== undefined) material.map = map;
    material.needsUpdate = true;
  };
  const numbers = (map: Texture) => {
    const material = new MeshBasicMaterial({ map, toneMapped: false });
    heldOut(material);
    return material;
  };

  return { renderer, scene, frame: () => frame, aim, light, shoot, keep, used, heldOut, asShown, numbers };
}
