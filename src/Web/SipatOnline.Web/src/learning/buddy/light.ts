/** Colours of the screen (#rrggbb, or its three numbers from 0 to 1) as light, and back: what is mixed or measured is only right as light. */

const inside = (value: number) => Math.max(0, Math.min(1, value));
export const toLinear = (value: number) => (value <= 0.04045 ? value / 12.92 : ((value + 0.055) / 1.055) ** 2.4);
const fromLinear = (value: number) => inside(value <= 0.0031308 ? value * 12.92 : 1.055 * value ** (1 / 2.4) - 0.055);
export const brightness = (red: number, green: number, blue: number) => red * 0.2126 + green * 0.7152 + blue * 0.0722;

export const partsOf = (color: string) => [1, 3, 5].map(at => parseInt(color.slice(at, at + 2), 16) / 255);
export const lightOf = (color: string) => partsOf(color).map(toLinear);
/** three numbers from 0 to 255, as a colour is written */
export const writtenOf = (parts: number[]) => `#${parts.map(value => Math.round(value).toString(16).padStart(2, '0')).join('')}`;
const written = (parts: number[]) => writtenOf(parts.map(value => inside(value) * 255));
export const colorOf = (light: number[]) => written(light.map(fromLinear));

/*
 * How the light of the scene becomes the colours of the screen (AgX), with a little more contrast and more colour: it is
 * the look of the characters. The graphics card does it for each point (developShader); here it is done for one colour.
 */
const inwards = [[0.544814746488245, 0.373787398372697, 0.0813978551390581], [0.140416948464053, 0.754137554567394, 0.105445496968552], [0.0888104196149096, 0.178871756420858, 0.732317823964232]];
const outwards = [[1.96489403299137, -0.855988495690215, -0.108898916004672], [-0.2993164064301, 1.3263979646198, -0.0270845997150571], [-0.164352742528393, -0.238183969428088, 1.40266671195648]];
const exposure = 1.18, contrast = 1.1, colourful = 1.12;
const knee = 0.18, power = 1.25, white = 16.29176;
const toe = (1 / knee - 1) * knee ** power;
const slope = (power * knee ** (power - 1) * toe) / (knee ** power + toe) ** 2;
const top = 1 - knee;
const reach = ((white - knee) ** 2 / top) * slope;

const through = (rows: number[][], [red, green, blue]: number[]) => rows.map(row => row[0] * red + row[1] * green + row[2] * blue);
const curved = (light: number) => {
  if (light < knee) return light ** power / (light ** power + toe);
  const rise = slope * (light - knee);
  return Math.min(1, (rise * (1 + (light - knee) / reach)) / (1 + rise / top) + knee);
};
function developed(light: number[]): number[] {
  const seen = through(outwards, through(inwards, light.map(value => value * exposure)).map(curved)).map(value => 0.5 + (fromLinear(value) - 0.5) * contrast);
  const grey = (seen[0] + seen[1] + seen[2]) / 3;
  return seen.map(value => inside(grey + (value - grey) * colourful));
}

const number = (value: number) => value.toFixed(8);
const matrix = (rows: number[][]) => `mat3(${[0, 1, 2].map(column => rows.map(row => number(row[column])).join(', ')).join(', ')})`;
export const developShader = `
vec3 toLight(vec3 c) {
  return mix(c / 12.92, pow((c + 0.055) / 1.055, vec3(2.4)), step(0.04045, c));
}

vec3 toScreen(vec3 c) {
  return mix(c * 12.92, 1.055 * pow(max(c, 0.0), vec3(1.0 / 2.4)) - 0.055, step(0.0031308, c));
}

vec3 develop(vec3 light) {
  vec3 c = ${matrix(inwards)} * max(light * ${number(exposure)}, 0.0);
  vec3 s = c - ${number(knee)}, rise = s * ${number(slope)};
  vec3 high = rise * (1.0 + s / ${number(reach)}) / (1.0 + rise / ${number(top)}) + ${number(knee)};
  vec3 low = pow(c, vec3(${number(power)}));
  low = low / (low + ${number(toe)});
  c = ${matrix(outwards)} * min(mix(high, low, vec3(lessThan(c, vec3(${number(knee)})))), 1.0);
  c = mix(vec3(0.5), clamp(toScreen(c), 0.0, 1.0), ${number(contrast)});
  c = mix(vec3(dot(vec3(0.33333333), c)), c, ${number(colourful)});
  return toLight(clamp(c, 0.0, 1.0));
}
`;

/** the light that falls on what faces who looks at the character: the sun of the stage, from the side, and the light around */
const front = 2.2;

/** What a paint looks like on a character. */
export const shownColor = (paint: string) => written(developed(lightOf(paint).map(value => value * front)));

/**
 * The paint that, on a character, looks this colour: the light of the stage makes every paint lighter, and what is of a
 * company has to come out in the company's colour. Each step brings what it looks like nearer to it. A vivid yellow is more
 * than the light lets a character be: it comes out paler, and the part between the least and the most goes up with the
 * least, or it would come out orange.
 */
export function paintFor(color: string): string {
  const asked = partsOf(color), wanted = asked.map(toLinear);
  const [least, middle, most] = [0, 1, 2].sort((a, b) => asked[a] - asked[b]);
  const share = (asked[middle] - asked[least]) / (asked[most] - asked[least] || 1);
  // in pure black the folds of the cloth, that give the character its shape, would not show
  const dark = Math.max(0, 0.01 - brightness(wanted[0], wanted[1], wanted[2]));
  let paint = wanted.map(value => Math.max(0.001, (value + dark) / 2));
  for (let step = 0; step < 40; step += 1) {
    const shown = developed(paint.map(value => value * front));
    const pale = Math.max(asked[least], shown[least]);
    const aimed = wanted.map((value, at) => (at === middle ? toLinear(Math.max(asked[middle], pale + (asked[most] - pale) * share)) : value));
    paint = paint.map((value, at) => Math.max(1e-4, Math.min(1, value * ((aimed[at] + dark + 0.004) / (toLinear(shown[at]) + 0.004)) ** 0.7)));
  }
  return colorOf(paint);
}
