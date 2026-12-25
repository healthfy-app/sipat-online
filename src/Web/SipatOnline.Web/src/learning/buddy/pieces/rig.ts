import { Group, Matrix4, Skeleton, type AnimationClip, type Bone, type Object3D } from 'three';
import { GLTFLoader, type GLTF } from 'three/examples/jsm/loaders/GLTFLoader.js';

/**
 * The skeleton every character has, and how it moves: KayKit Adventurers by Kay Lousberg, CC0 (see LICENSE-KayKit.txt).
 */

const moves = new URL('../library/movimentos.glb', import.meta.url).href;

/** the bones that pull the clothes, in the order the library counts them */
const pulling = [
  'hips', 'spine', 'chest', 'head', 'upperarml', 'lowerarml', 'wristl', 'handl', 'upperarmr', 'lowerarmr', 'wristr', 'handr',
  'upperlegl', 'lowerlegl', 'footl', 'toesl', 'upperlegr', 'lowerlegr', 'footr', 'toesr',
];

let file: Promise<ArrayBuffer> | null = null;
const fetched = () => {
  file ??= fetch(moves).then(response => { if (!response.ok) throw new Error('The skeleton did not come.'); return response.arrayBuffer(); });
  file.catch(() => { file = null; });
  return file;
};

interface Rig {
  model: Object3D;
  clips: AnimationClip[];
  skeleton: Skeleton;
  head: Object3D;
  /** where what is worn on the head hangs: it follows the head, and its pieces are placed as in the whole body */
  crown: Group;
}

export async function loadRig(): Promise<Rig> {
  const { scene: model, animations: clips }: GLTF = await new GLTFLoader().parseAsync(await fetched(), '');
  model.updateMatrixWorld(true);
  const bones = pulling.map(name => {
    const bone = model.getObjectByName(name);
    if (!bone) throw new Error(`A skeleton with no ${name}.`);
    return bone as Bone;
  });
  const skeleton = new Skeleton(bones, bones.map(bone => new Matrix4().copy(bone.matrixWorld).invert()));
  const head = bones[pulling.indexOf('head')];
  const crown = new Group();
  crown.applyMatrix4(skeleton.boneInverses[pulling.indexOf('head')]);
  head.add(crown);
  return { model, clips, skeleton, head, crown };
}
