import { squareOf } from './grain';
import { stuffs, type Stuff } from './stuffs';

/**
 * What tells one material from another in the light. A toy looks like plastic when everything on it shines the same way;
 * so here cloth does not shine and has a down on it, leather shines a little, a hard hat a lot, the light goes into the
 * skin and comes out red, and on the hair it slides along the locks.
 */

const list = (values: number[]) => values.map(value => value.toFixed(6)).join(', ');
const each = <T>(of: Record<Stuff, T>) => stuffs.map(stuff => of[stuff]);

/** Of each material: how rough it is and how much it shines (of what is smooth, the piece says how rough). */
const shines: Record<Stuff, [number, number]> = { smooth: [0.22, 0.62], cloth: [0.92, 0.14], denim: [0.9, 0.14], leather: [0.44, 0.5], tape: [0.4, 0.42], rubber: [0.72, 0.26], hair: [0.62, 0.16], curls: [0.95, 0.1] };
/** And how much is seen of its grain: how much it leans, how dark its creases are, how much its tone changes. */
const reliefs: Record<Stuff, [number, number, number]> = { smooth: [0, 0, 0], cloth: [0.55, 0.34, 0.12], denim: [0.4, 0.28, 0.15], leather: [0.42, 0.4, 0.16], tape: [0.3, 0.3, 0.2], rubber: [0.2, 0.15, 0], hair: [0.46, 0.42, 0.26], curls: [0.7, 0.62, 0.3] };

/**
 * How far under the skin the light goes, red the farthest: around the form and past the edge of a shadow. It is the
 * light of a wide spot instead of a point (the fit of Stephen Hill), as strong as it was where it falls straight.
 */
const reach = [0.4, 0.25, 0.18];
const spread = reach.map(far => {
  const once = Math.exp(-1 / far), twice = once * once;
  const scale = 1 + 2 * twice - far, rest = (once - twice) * far - twice, root = Math.sqrt(1 - scale), half = root / 1.44;
  const straight = 0.36 <= half ? (0.36 + half) ** 2 / root : 1;
  return { scale: scale / (scale * straight + rest), rest: rest / (scale * straight + rest), root, half };
});
const three = (of: keyof (typeof spread)[number]) => `vec3(${list(spread.map(color => color[of]))})`;

export const surfaceStart = `
uniform lowp sampler2DArray grain;
flat varying int vStuff;
varying vec3 vWhere;   // where it is on a character that stands still
varying vec3 vFacing;  // and which way it faces there
varying vec2 vStrand;
varying vec4 vWay;  // and how sure that is
const float SQUARES[${stuffs.length}] = float[${stuffs.length}](${list(each(squareOf))});
const vec2 SHINES[${stuffs.length}] = vec2[${stuffs.length}](${each(shines).map(pair => `vec2(${list(pair)})`).join(', ')});
const vec3 RELIEFS[${stuffs.length}] = vec3[${stuffs.length}](${each(reliefs).map(relief => `vec3(${list(relief)})`).join(', ')});

float thread = 0.0;  // of hair: how much lighter this thread is than the ones around it
float sure = 1.0;    // and how much there is a thread to follow
float reached = 1.0;  // how much of the light around gets here: less in a fold, or where two things meet

// What a slope drawn on the material does to the way it faces.
vec3 leaning(vec3 slope, vec3 facing) {
  vec3 right = dFdx(-vViewPosition), up = dFdy(-vViewPosition), a = cross(up, facing), b = cross(facing, right);
  float size = dot(right, a);
  return (a * dot(dFdx(vWhere), slope) + b * dot(dFdy(vWhere), slope)) * sign(size) / max(abs(size), 1e-12);
}

vec3 underSkin(float facing) {
  vec3 a = vec3(0.36 * facing), n = a + ${three('half')};
  return ${three('scale')} * mix(vec3(saturate(facing)), n * n / ${three('root')}, vec3(lessThanEqual(abs(a), ${three('half')}))) + ${three('rest')};
}
`;

/** The threads, the ribs or the creases of what it is made of. */
export const fragmentGrain = `
// at the tip of a lock the normals may cancel each other: there it looks at the camera
if (dot(vNormal, vNormal) < 0.04) normal = normalize(vViewPosition);
#if !defined(EYE) && !defined(GLASS)
{
  vec3 side = pow(abs(normalize(vFacing)), vec3(8.0));
  side /= side.x + side.y + side.z;
  vec3 at = vWhere / SQUARES[vStuff], relief = RELIEFS[vStuff] * (1.0 - vIs.x);
  // hair is not laid on it: it goes along each lock, and looks the same for a long way
  vec2 lock = vStrand / SQUARES[vStuff] * vec2(1.0, 0.13);
  bool hair = vIs.y > 0.5;
  vec4 x = texture(grain, vec3(hair ? lock : at.zy, vStuff)), y = texture(grain, vec3(hair ? lock : at.xz, vStuff)), z = texture(grain, vec3(hair ? lock : at.xy, vStuff));
  vec4 seen = side.x * x + side.y * y + side.z * z;
  vec3 slope = side.x * vec3(0.0, x.g - 0.5, x.r - 0.5) + side.y * vec3(y.r - 0.5, 0.0, y.g - 0.5) + side.z * vec3(z.r - 0.5, z.g - 0.5, 0.0);
  if (hair) {
    sure = smoothstep(0.35, 0.95, vWay.w);
    seen = mix(vec4(0.5, 0.5, 0.62, 0.5), seen, sure);
    thread = (seen.a - 0.5) * 2.0;
    vec3 along = normalize(vWay.xyz - normal * dot(vWay.xyz, normal));
    normal = normalize(normal - cross(normal, along) * (seen.r - 0.5) * 2.0 * relief.x);
  } else normal = normalize(normal - leaning(slope * 2.0 * relief.x, normal));
  float tone = (seen.a - 0.5) * 2.0 * relief.z;
  diffuseColor.rgb *= (1.0 - relief.y * (1.0 - seen.b)) * (1.0 + min(tone, 0.0));
  diffuseColor.rgb = vStuff >= ${stuffs.indexOf('hair')} ? diffuseColor.rgb * (1.0 + max(tone, 0.0)) : mix(diffuseColor.rgb, diffuseColor.rgb * 0.5 + 0.34, max(tone, 0.0));
  roughnessFactor = min(1.0, roughnessFactor + relief.y * 0.4 * (1.0 - seen.b));
}
#endif
`;

/**
 * How the light falls on it. On skin, some of it goes in and comes out red (underSkin). On hair it slides along the lock,
 * and shines twice: once white, once in the colour of the hair. On cloth, the down of its threads catches it at the edges.
 */
export const fragmentLight = `
void RE_Direct_Character(const in IncidentLight light, const in vec3 at, const in vec3 facing, const in vec3 seen, const in vec3 coat, const in PhysicalMaterial material, inout ReflectedLight reflected) {
  float straight = dot(facing, light.direction), fallen = saturate(straight), toEye = saturate(dot(facing, seen));
  vec3 middle = normalize(light.direction + seen);
  if (vIs.x > 0.5) {
    // what faces away from the light is dark by itself: the shadow it casts on itself would only cut the red short
    vec3 whole = directionalLights[0].color;
    float clear = mix(1.0, light.color.g / whole.g, smoothstep(-0.1, 0.35, straight));
    reflected.directDiffuse += whole * pow(vec3(clear), vec3(0.74, 0.96, 1.0)) * underSkin(straight) * BRDF_Lambert(material.diffuseContribution);
    reflected.directSpecular += light.color * fallen * BRDF_GGX(light.direction, seen, facing, material);
    return;
  }
  if (vIs.y > 0.5) {
    // the light slides along the lock, and each thread sends it back from a little higher or lower
    vec3 along = normalize(vWay.xyz - facing * dot(vWay.xyz, facing));
    float high = dot(normalize(along + facing * (0.16 * thread - 0.1)), middle), low = dot(normalize(along + facing * (0.2 * thread + 0.14)), middle);
    float white = pow(max(1.0 - high * high, 0.0), 46.0), own = pow(max(1.0 - low * low, 0.0), 8.0), lit = saturate(straight * 0.75 + 0.25);
    white = mix(0.12, white, sure);
    own = mix(0.5, own, sure);
    reflected.directDiffuse += light.color * BRDF_Lambert(material.diffuseContribution) * mix(fallen, lit * lit, 0.6);
    reflected.directSpecular += light.color * sqrt(fallen) * (white * (0.008 + 0.35 * material.diffuseColor) * 0.42 + own * material.diffuseColor * 0.16);
    return;
  }
  float across = saturate(dot(light.direction, middle)), grazing = 2.0 * across * across * material.roughness - 0.5;
  float spread = RECIPROCAL_PI * fallen * (1.0 + grazing * pow(1.0 - toEye, 5.0)) * (1.0 + grazing * pow(1.0 - fallen, 5.0));
  reflected.directDiffuse += light.color * material.diffuseContribution * spread;
  reflected.directSpecular += light.color * fallen * BRDF_GGX(light.direction, seen, facing, material);
}
#undef RE_Direct
#define RE_Direct RE_Direct_Character
`;

/** Where little light gets, some of it still bounces from side to side, and takes the colour of what it touches. */
export const fragmentReached = `
{
  vec3 own = material.diffuseColor, a = 2.0404 * own - 0.3324, b = -4.7951 * own + 0.6417, c = 2.7552 * own + 0.6903;
  vec3 around = max(vec3(reached), ((reached * a + b) * reached + c) * reached);
  if (vIs.x > 0.5) around = pow(around, vec3(0.9, 0.98, 1.0));
  reflectedLight.indirectDiffuse *= around;
  reflectedLight.directDiffuse *= mix(vec3(1.0), around, 0.55);
  reflectedLight.indirectSpecular *= reached;
  reflectedLight.directSpecular *= reached;
}
`;

/** A thread of light around the character, that keeps it apart from what is behind: cold from one side, warm from the other. */
export const fragmentGlow = `
#if !defined(EYE) && !defined(GLASS) && !defined(LOGO)
{
  float edge = pow(clamp(1.0 - dot(normal, normalize(vViewPosition)), 0.0, 1.0), 3.0);
  vec3 behind = vec3(0.62, 0.8, 1.0) * saturate(dot(normal, vec3(0.86, 0.38, -0.34))) + vec3(1.0, 0.82, 0.6) * 0.8 * saturate(dot(normal, vec3(-0.88, 0.3, -0.37)));
  glow += (diffuseColor.rgb * 0.9 + 0.035) * behind * edge * reached * 1.5;
}
#endif
totalEmissiveRadiance = glow;
`;
