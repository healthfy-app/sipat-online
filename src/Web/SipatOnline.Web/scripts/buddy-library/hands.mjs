/**
 * The hands, with their forearms: closed and plump, their fingers only marked. One was modelled for this in Blender
 * (hand.json, in tenths of a millimetre, pointing up); the two of a character are that one laid along each arm.
 */
import { readFileSync } from 'node:fs';

const { places, facings, index } = JSON.parse(readFileSync(new URL('./hand.json', import.meta.url), 'utf8'));

/** where the arm goes through, how far out the wrist is, and how much the hand is turned around it when the arm hangs */
const up = 1.105, near = -0.011, wrist = 0.745, turned = 55 * Math.PI / 180;

/** what the skin is, and that a hand turns with its arm: SKIN and HAND in shaders.ts */
const marks = 16 + 32;

const eased = (from, to, at) => { const t = Math.max(0, Math.min(1, (at - from) / (to - from))); return t * t * (3 - 2 * t); };
/** how much of each place the forearm pulls, and not the upper arm: the elbow is in the middle */
const lowerAt = out => eased(0.41, 0.48, out);

/** `bones` are those of the arms in the skeleton: [upper, lower] right, then left. */
export function handsOf(skin, bones) {
  const count = places.length / 3, cos = Math.cos(turned), sin = Math.sin(turned);
  const four = values => Uint8Array.from({ length: count * 8 }, (_, at) => values[at % 4]);
  const hands = {
    position: new Float32Array(count * 6), normal: new Float32Array(count * 6), index: new Uint32Array(index.length * 2),
    paint: four([skin, skin, 128, 0]), finish: four([153, 0, 0, marks]), tint: four([0, 0, 0, 255]), grip: four([0, 0, 0, 0]), joint: new Uint8Array(count * 8), weight: new Float32Array(count * 8),
  };
  [-1, 1].forEach((side, hand) => {
    for (let at = 0; at < count; at += 1) {
      const vertex = hand * count + at, [x, y, z] = places.slice(at * 3, at * 3 + 3).map(value => value / 1e4), [a, b, c] = facings.slice(at * 3, at * 3 + 3).map(value => value / 1e3);
      hands.position.set([side * (wrist + z), up + y * cos - x * sin, near + y * sin + x * cos], vertex * 3);
      hands.normal.set([side * c, b * cos - a * sin, b * sin + a * cos], vertex * 3);
      const lower = lowerAt(wrist + z);
      hands.joint.set(bones[hand], vertex * 4);
      hands.weight.set([1 - lower, lower], vertex * 4);
    }
    // one is the mirror of the other: its corners are counted the other way
    for (let at = 0; at < index.length; at += 3) hands.index.set([index[at], index[at + (side < 0 ? 1 : 2)], index[at + (side < 0 ? 2 : 1)]].map(vertex => hand * count + vertex), hand * index.length + at);
  });
  return hands;
}

/** how thick a bare arm is on its way to the forearm of the hand: it covers where that begins, and ends just inside it */
const thick = [[0.27, 0.09], [0.32, 0.087], [0.36, 0.0825], [0.4, 0.0752], [0.425, 0.0708], [0.45, 0.0681], [0.48, 0.065]];

/** The bare arms of who wears short sleeves, from inside the sleeve to the elbow; `bones` as in handsOf. */
export function armsOf(skin, bones) {
  const around = 28, steps = 16, count = (steps + 1) * around, [first, last] = [thick[0][0], thick.at(-1)[0]];
  const four = values => Uint8Array.from({ length: count * 8 }, (_, at) => values[at % 4]);
  const arms = { position: new Float32Array(count * 6), normal: new Float32Array(count * 6), index: [], paint: four([skin, skin, 128, 0]), finish: four([153, 0, 0, 16]), tint: four([0, 0, 0, 255]), grip: four([0, 0, 0, 0]), joint: new Uint8Array(count * 8), weight: new Float32Array(count * 8) };
  const wide = out => { const next = Math.max(1, thick.findIndex(([at]) => at >= out)), [[a, from], [b, to]] = [thick[next - 1], thick[next]]; return from + (to - from) * Math.max(0, Math.min(1, (out - a) / (b - a))); };
  // the same curve without its corners
  const soft = out => [-2, -1, 0, 1, 2].reduce((sum, by) => sum + wide(Math.max(first, Math.min(last, out + by * 0.008))), 0) / 5;
  [-1, 1].forEach((side, arm) => {
    for (let step = 0; step <= steps; step += 1) for (let turn = 0; turn < around; turn += 1) {
      const vertex = arm * count + step * around + turn, out = first + (last - first) * step / steps, angle = turn / around * 2 * Math.PI, far = soft(out), narrows = (soft(out + 0.004) - soft(out - 0.004)) / 0.008;
      const long = Math.hypot(1, narrows), lower = lowerAt(out);
      arms.position.set([side * out, up - 0.004 * (1 - eased(0.3, 0.45, out)) + Math.cos(angle) * far, near + Math.sin(angle) * far], vertex * 3);
      arms.normal.set([-side * narrows / long, Math.cos(angle) / long, Math.sin(angle) / long], vertex * 3);
      arms.joint.set(bones[arm], vertex * 4);
      arms.weight.set([1 - lower, lower], vertex * 4);
      if (step === steps) continue;
      const beside = arm * count + step * around + (turn + 1) % around;
      arms.index.push(...(side < 0 ? [vertex, vertex + around, beside, beside, vertex + around, beside + around] : [vertex, beside, vertex + around, beside, beside + around, vertex + around]));
    }
  });
  arms.index = Uint32Array.from(arms.index);
  return arms;
}
