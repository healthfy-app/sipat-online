import { BufferAttribute, BufferGeometry, CanvasTexture, DataTexture, DataUtils, DoubleSide, FrontSide, Group, HalfFloatType, LinearFilter, Mesh, MeshDepthMaterial, MeshStandardMaterial, RepeatWrapping, RGFormat, SkinnedMesh, SRGBColorSpace, Vector2, Vector3, Vector4 } from 'three';
import { developShader, paintFor, partsOf } from '../light';
import { faceGrid } from '../pieces/skull';
import { grainTexture } from './grain';
import { paintOrder, type Paint } from './paintOrder';
import { fragmentColor, fragmentEnd, fragmentShine, fragmentStart, vertexNearer, vertexPaint, vertexPaintStart, vertexShape, vertexStart } from './shaders';
import { fragmentGlow, fragmentGrain, fragmentLight, fragmentReached } from './surfaces';

/** The materials of a character. What is of it alone (its colours, its face, whether it blinks) is in `now`, shared by them all. */

const place = (paint: Paint) => paintOrder.indexOf(paint);

const freshState = () => ({
  paints: { value: new Float32Array(paintOrder.length * 3) },
  hairPaints: { value: [place('hair'), place('beard'), place('secondHair')] },
  eyePaints: { value: [new Vector3(), new Vector3(), new Vector3()] },
  streak: { value: new Vector4() },
  face: { value: null as DataTexture | null },
  sideways: { value: 0 },
  pressed: { value: new Vector4() },
  hatted: { value: false },
  blink: { value: 0 },
  lid: { value: 0 },
  turned: { value: new Vector2() },
  grain: { value: grainTexture() },
});

/** How far the skin is in each direction, on this shape of face, and how much of that is of this shape alone. */
function faceTexture(radius: Float32Array, apart?: Float32Array): DataTexture {
  const both = new Uint16Array(radius.length * 2);
  radius.forEach((far, at) => {
    const own = apart?.[at] ?? 0;
    both[at * 2] = DataUtils.toHalfFloat(far + own);
    both[at * 2 + 1] = DataUtils.toHalfFloat(own);
  });
  const texture = new DataTexture(both, faceGrid.around, faceGrid.down, RGFormat, HalfFloatType);
  texture.wrapS = RepeatWrapping;
  texture.magFilter = texture.minFilter = LinearFilter;
  texture.needsUpdate = true;
  return texture;
}

/** The material of what is around a character, that looks this colour in the same light. */
export function stageMaterial(color: string) {
  const material = new MeshStandardMaterial({ color: paintFor(color), roughness: 0.8, toneMapped: false });
  material.onBeforeCompile = shader => {
    shader.fragmentShader = shader.fragmentShader
      .replace('#include <common>', `#include <common>\n${developShader}`)
      .replace('#include <opaque_fragment>', 'outgoingLight = develop(outgoingLight);\n#include <opaque_fragment>');
  };
  return material;
}

export function createMaterials() {
  const now = freshState();
  const made = (kind: 'solid' | 'glass' | 'eye' | 'logo', picture?: CanvasTexture) => {
    const clear = kind === 'glass' || kind === 'logo';
    const material = new MeshStandardMaterial({ side: kind === 'eye' || kind === 'logo' ? FrontSide : DoubleSide, transparent: clear, depthWrite: !clear, toneMapped: false });
    if (kind !== 'solid') material.defines = { ...material.defines, [kind.toUpperCase()]: '' };
    material.onBeforeCompile = shader => {
      Object.assign(shader.uniforms, now, picture && { picture: { value: picture } });
      shader.vertexShader = shader.vertexShader
        .replace('#include <common>', `#include <common>\n${vertexStart}${vertexPaintStart}`)
        .replace('#include <beginnormal_vertex>', `${vertexShape}${vertexPaint}`)
        .replace('#include <begin_vertex>', 'vec3 transformed = shaped;')
        .replace('#include <project_vertex>', vertexNearer);
      shader.fragmentShader = shader.fragmentShader
        .replace('#include <common>', `#include <common>\n${fragmentStart}`)
        .replace('#include <lights_physical_pars_fragment>', `#include <lights_physical_pars_fragment>\n${fragmentLight}`)
        .replace('#include <color_fragment>', fragmentColor)
        .replace('#include <roughnessmap_fragment>', 'float roughnessFactor = rough;')
        .replace('#include <metalnessmap_fragment>', 'float metalnessFactor = clamp(vFinish.y, 0.0, 1.0);')
        .replace('#include <normal_fragment_maps>', fragmentGrain)
        .replace('#include <emissivemap_fragment>', fragmentGlow)
        .replace('#include <lights_physical_fragment>', `#include <lights_physical_fragment>\n${fragmentShine}`)
        // the surroundings are only there to be reflected: the light that comes from everywhere is the ambient one
        .replace('#include <lights_fragment_maps>', '#include <lights_fragment_maps>\niblIrradiance = vec3(0.0);')
        .replace('#include <aomap_fragment>', fragmentReached)
        .replace('#include <opaque_fragment>', `${fragmentEnd}#include <opaque_fragment>`);
    };
    return material;
  };
  // its shadow has the form it is shown with, the hair pressed under the hard hat and all
  const shadow = new MeshDepthMaterial();
  shadow.onBeforeCompile = shader => {
    Object.assign(shader.uniforms, now);
    shader.vertexShader = shader.vertexShader
      .replace('#include <common>', `#include <common>\n${vertexStart}`)
      .replace('#include <begin_vertex>', `${vertexShape}\nvec3 transformed = shaped;`);
  };
  const kinds = { solid: made('solid'), glass: made('glass'), eye: made('eye') };
  // on nobody: it keeps ready what each logo is drawn with
  const anyLogo = made('logo');

  return {
    ...kinds, shadow,
    now,
    /** One of everything a character can be made of, on what bends and on what does not: what the card has to get ready. */
    samples() {
      // how a material is drawn also depends on what its shape brings: these two, as every piece does
      const point = new BufferAttribute(new Float32Array(3), 3), shape = new BufferGeometry().setAttribute('position', point).setAttribute('normal', point);
      return new Group().add(...[...Object.values(kinds), anyLogo].flatMap(material => [new Mesh(shape, material), new SkinnedMesh(shape, material)]));
    },
    /** the material of a patch with this picture on it; whoever asks lets it go */
    logo(canvas: HTMLCanvasElement) {
      const picture = new CanvasTexture(canvas);
      picture.flipY = false;
      picture.colorSpace = SRGBColorSpace;
      picture.anisotropy = 4;
      const material = made('logo', picture);
      material.addEventListener('dispose', () => picture.dispose());
      return material;
    },
    /** the colour of each paint (#rrggbb), in the order of paintOrder */
    paint(colors: string[]) {
      now.paints.value.set(colors.flatMap(partsOf));
      const eye = now.eyePaints.value;
      (['iris', 'skin', 'eye'] as const).forEach((paint, at) => eye[at].fromArray(now.paints.value, place(paint) * 3));
    },
    shape(radius: Float32Array, apart?: Float32Array) {
      now.face.value?.dispose();
      now.face.value = faceTexture(radius, apart);
    },
    dispose() {
      [...Object.values(kinds), anyLogo, shadow].forEach(material => material.dispose());
      now.face.value?.dispose();
      now.grain.value.dispose();
    },
  };
}
