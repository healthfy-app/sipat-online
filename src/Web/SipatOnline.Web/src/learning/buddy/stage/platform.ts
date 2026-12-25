import { CylinderGeometry, Mesh, TorusGeometry, type Scene } from 'three';
import { colors } from '@/ui/colors';
import { stageMaterial } from '../body/materials';

export interface PlatformColors {
  /** in the company's colour (#rrggbb), and a light one of it */
  base: string;
  rim: string;
}

/** What a character stands on: a white drum with a light edge, over a base in the company's colour. */
export function addPlatform(scene: Scene, { base, rim }: PlatformColors) {
  const top = new Mesh(new CylinderGeometry(0.95, 0.89, 0.19, 72), stageMaterial(colors.white));
  top.position.y = -0.095;
  top.receiveShadow = true;
  const step = new Mesh(new CylinderGeometry(1.07, 1.01, 0.13, 72), stageMaterial(base));
  step.position.y = -0.25;
  const edge = new Mesh(new TorusGeometry(0.95, 0.025, 12, 96), stageMaterial(rim));
  edge.rotation.x = Math.PI / 2;
  scene.add(top, step, edge);
}
