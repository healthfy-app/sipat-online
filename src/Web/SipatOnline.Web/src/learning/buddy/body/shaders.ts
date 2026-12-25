import { developShader } from '../light';
import { paintOrder } from './paintOrder';

/**
 * How a piece of the library is shown, on top of the standard material of three.js. The pieces have no colour and no
 * final form: both are worked out here for each vertex, from what the person chose. So another hair colour, another
 * shape of face or a blink are a few numbers, and no mesh is made again.
 *
 * Of each vertex, a byte each (0 to 1 here):
 *   paint   its paint, a second one, its light (the shade under a fold, the gleam of an edge) and how much of the second
 *   finish  how rough, how metallic, how much it follows the shape of the face, and what it is (the numbers below)
 *   tint    on a hair, where each kind of second colour goes; on the skin, the hair and the beard painted on it; on
 *           glass, how solid it is; on an eye, where it is from the middle of the iris; on a logo, its place on the picture
 *   grip    on a hair, how much each kind of band presses it down; on a lash, how much it drops when the eye shuts
 */

export const vertexStart = `
const int BLINKS = 1;
const int SIDE = 2;
const int HAIR = 4;
const int GLOWS = 8;
const int SKIN = 16;
const vec3 MIDDLE = vec3(0.0, 1.72, 0.0);  // of the head
const vec2 GRID = vec2(56.0, 36.0);  // the directions a face is measured in: around, and from top to bottom
const float PRESS = 0.14;
const float DROP = 0.186;
const float TURN = 6.283185307179586;

attribute vec4 paint;
attribute vec4 finish;
attribute vec4 tint;
attribute vec4 grip;

uniform sampler2D face;
uniform float sideways;
uniform vec4 pressed;
uniform bool hatted;
uniform float blink;
uniform float lid;

// How far the skin is in this direction, and how much of that is of this shape of face alone.
vec2 faceAt(float around, float down) {
  return textureLod(face, vec2(around + 0.5 / GRID.x, (clamp(down, 0.0, 1.0) * (GRID.y - 1.0) + 0.5) / GRID.y), 0.0).rg;
}

// How far out of the head the hair may go under a hard hat, at this height.
float room(float y) {
  return y < 1.8 ? mix(0.40, 0.11, clamp((y - 1.45) / 0.35, 0.0, 1.0)) : mix(0.11, 0.006, clamp((y - 1.8) / 0.12, 0.0, 1.0));
}

void shapeUp(inout vec3 p, inout vec3 n, float follows, int is) {
  vec3 d = normalize(p - MIDDLE);
  float around = atan(d.x, d.z + 1e-6) / TURN;
  float down = acos(clamp(d.y, -1.0, 1.0)) / PI;
  vec2 here = faceAt(around, down);
  vec2 pace = vec2(1.0 / GRID.x, 1.0 / (GRID.y - 1.0));
  float across = faceAt(around + pace.x, down).g - faceAt(around - pace.x, down).g;
  float along = faceAt(around, down + pace.y).g - faceAt(around, down - pace.y).g;
  float a = around * TURN, b = down * PI;
  vec3 slope = vec3(cos(a), 0.0, -sin(a)) * across / (2.0 * pace.x * TURN * max(sin(b), 0.2)) + vec3(cos(b) * sin(a), -sin(b), cos(b) * cos(a)) * along / (2.0 * pace.y * PI);
  p += d * here.g * follows;
  n = normalize(n - slope * follows * dot(n, d) / max(here.r, 0.2));

  if ((is & SIDE) != 0) p.x += sign(p.x) * sideways;
  if ((is & HAIR) != 0) {
    p -= d * dot(pressed, grip) * PRESS;
    if (hatted) {
      float r = length(p - MIDDLE), fits = room(p.y);
      p = MIDDLE + d * (min(r, here.r) + fits * tanh(max(r - here.r, 0.0) / fits));
    }
  }
  if ((is & BLINKS) != 0) p.y -= grip.r * DROP * max(lid, blink);
}
`;

/** In place of the normal and of the position the mesh brings. */
export const vertexShape = `
int is = int(finish.a * 255.0 + 0.5);
vec3 shaped = position;
vec3 objectNormal = normal;
if (finish.b > 0.0 || is != 0) shapeUp(shaped, objectNormal, finish.b, is);
`;

export const vertexPaintStart = `
uniform vec3 paints[${paintOrder.length}];
uniform ivec3 hairPaints;  // hair, beard, second colour of the hair
uniform vec4 streak;

varying vec3 vPaint;
varying vec4 vFinish;
varying vec2 vIs;  // skin, hair
#ifdef EYE
varying vec3 vEye;  // across and up in radii of the iris, and the height in the opening of the eye
#endif
#ifdef LOGO
varying vec2 vPicture;
#endif
`;

export const vertexPaint = `
vec3 painted = paints[int(paint.r * 255.0 + 0.5)];
if ((is & HAIR) != 0) painted = mix(painted, paints[hairPaints.z], dot(streak, tint));
painted = mix(painted, paints[int(paint.g * 255.0 + 0.5)], paint.a);
if ((is & SKIN) != 0) painted = mix(mix(painted, paints[hairPaints.x], tint.r), paints[hairPaints.y], tint.g);
vPaint = clamp(painted * paint.b * 2.0, 0.0, 1.0);
vFinish = vec4(finish.rg, (is & GLOWS) != 0 ? 1.0 : 0.0, tint.a);
vIs = vec2((is & SKIN) != 0 ? 1.0 : 0.0, (is & HAIR) != 0 ? 1.0 : 0.0);
#define TWO_BYTES (vec2(65280.0, 255.0) / 65535.0)
#ifdef EYE
vEye = vec3((dot(tint.xy, TWO_BYTES) - 0.5) * 6.0, (dot(tint.zw, TWO_BYTES) - 0.5) * 6.0, dot(grip.xy, TWO_BYTES));
#endif
#ifdef LOGO
vPicture = vec2(dot(tint.xy, TWO_BYTES), dot(tint.zw, TWO_BYTES));
#endif
`;

export const fragmentStart = `
varying vec3 vPaint;
varying vec4 vFinish;
varying vec2 vIs;
#ifdef EYE
varying vec3 vEye;
uniform vec3 eyePaints[3];  // iris, skin, lash
uniform float blink;
uniform float lid;

// A smooth step that also goes backwards.
float eased(float from, float to, float at) {
  float t = clamp((at - from) / (to - from), 0.0, 1.0);
  return t * t * (3.0 - 2.0 * t);
}
#endif
#ifdef LOGO
varying vec2 vPicture;
uniform sampler2D picture;
#endif

${developShader}`;

/** What each kind of piece is, at a point: its colour, how rough and metallic it is, how it shines by itself. */
export const fragmentColor = `
vec3 own = toLight(clamp(vPaint, 0.0, 1.0));
float rough = vIs.x > 0.5 ? 0.62 : max(vFinish.x, vIs.y > 0.5 ? 0.48 : 0.4);
// what is matt does not shine: coily hair, a beard, cloth
float shiny = vIs.x > 0.5 ? 0.3 : 0.45 * (1.0 - 0.8 * smoothstep(0.45, 0.7, rough));
vec3 glow = own * vFinish.z * 0.35;
#ifdef GLASS
rough = clamp(vFinish.x, 0.06, 1.0);
shiny = 0.5;
diffuseColor.a = vFinish.w;
#endif
#ifdef LOGO
vec4 seen = texture2D(picture, vPicture);
own = vec3(1.0);
diffuseColor.a = seen.a;
rough = 0.6;
shiny = 0.3;
#endif
#ifdef EYE
{
  float x = vEye.x, y = vEye.y, t = vEye.z, r = length(vEye.xy);
  vec3 c = vec3(0.965, 0.945, 0.925) * (0.84 + 0.16 * eased(1.32, 0.92, abs(x)));
  vec3 i = eyePaints[0] * (0.50 + 0.75 * eased(0.60, -0.80, y)) + (eyePaints[0] * 0.45 + 0.10) * eased(0.62, 0.0, length(vec2(x * 0.85, y + 0.62)));
  i *= 1.0 - 0.62 * eased(0.72, 0.98, r);
  c = mix(c, i, eased(1.02, 0.97, r));
  c = mix(c, vec3(0.045, 0.030, 0.030), eased(0.56, 0.50, r));
  float low = max(lid, blink), high = 1.0 - low * 0.93;
  c *= 0.62 + 0.38 * eased(0.02, 0.26, high - t);  // the shadow of the lid
  float gleam = max(eased(1.10, 0.90, length(vec2((x + 0.32) / 0.27, (y - 0.36) / 0.30))), 0.80 * eased(1.15, 0.85, length(vec2(x - 0.36, y + 0.40)) / 0.125));
  c = mix(c, vec3(1.0), gleam);
  float shut = 0.0;
  if (low > 0.0) {
    shut = eased(high - 0.005, high + 0.005, t);
    c = mix(c, eyePaints[1] * 0.95, shut);
    float line = eased(high - 0.085, high - 0.070, t) * eased(high + 0.030, high + 0.015, t);
    c = mix(c, eyePaints[2], line);
    shut = max(shut, line);
  }
  own = toLight(clamp(c, 0.0, 1.0));
  rough = mix(0.12, 0.62, shut);
  shiny = mix(0.5, 0.3, shut);
  glow = own * gleam * (1.0 - shut) * 0.35;
}
#endif
diffuseColor.rgb = own;
`;

/** A thread of sky around the character, that keeps it apart from what is behind. */
export const fragmentGlow = `
#if !defined(EYE) && !defined(GLASS) && !defined(LOGO)
glow += (own * 0.6 + 0.05) * vec3(0.55, 0.62, 0.78) * 0.55 * pow(clamp(1.0 - dot(normal, normalize(vViewPosition)), 0.0, 1.0), 3.0);
#endif
totalEmissiveRadiance = glow;
`;

/** How much of the light bounces off, as from a polished thing. */
export const fragmentShine = `
material.specularColor = vec3(0.16 * shiny * shiny);
material.specularColorBlended = mix(material.specularColor, diffuseColor.rgb, metalnessFactor);
material.specularF90 = clamp(dot(material.specularColor, vec3(16.5)), metalnessFactor, 1.0);
`;

/** The logo of a company keeps its own colours: the light only makes it lighter or darker, as it does to white. */
export const fragmentEnd = `
outgoingLight = develop(outgoingLight);
#ifdef LOGO
outgoingLight *= seen.rgb;
#endif
`;

/** How the light falls on it (Burley): some of it goes into the skin and comes out red, also on the side away from the light. */
export const fragmentLight = `
void RE_Direct_Character(const in IncidentLight light, const in vec3 at, const in vec3 facing, const in vec3 seen, const in vec3 coat, const in PhysicalMaterial material, inout ReflectedLight reflected) {
  float fallen = saturate(dot(facing, light.direction));
  float across = saturate(dot(light.direction, normalize(light.direction + seen)));
  float grazing = 2.0 * across * across * material.roughness - 0.5;
  float spread = RECIPROCAL_PI * fallen * (1.0 + grazing * pow(1.0 - saturate(dot(facing, seen)), 5.0)) * (1.0 + grazing * pow(1.0 - fallen, 5.0));
  vec3 through = vIs.x * material.diffuseColor * vec3(0.26, 0.11, 0.07);
  reflected.directDiffuse += light.color * material.diffuseContribution * (spread + (RECIPROCAL_PI - spread) * through);
  reflected.directSpecular += light.color * fallen * BRDF_GGX(light.direction, seen, facing, material);
}
#undef RE_Direct
#define RE_Direct RE_Direct_Character
`;
