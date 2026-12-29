import { CanvasTexture, Mesh, MeshBasicMaterial, PlaneGeometry } from 'three';
import { keptDrawing } from '../device';
import { underFeet } from './stageColors';

/** The soft spot under the character's feet: dark where they touch the floor and soon gone. */
export function contactShadow() {
  const canvas = document.createElement('canvas');
  canvas.width = canvas.height = 128;
  const context = canvas.getContext('2d', keptDrawing);
  if (context) {
    const gradient = context.createRadialGradient(64, 64, 2, 64, 64, 62);
    for (const [at, dark] of [[0, 0.42], [0.3, 0.3], [0.55, 0.12], [0.8, 0.03], [1, 0]]) gradient.addColorStop(at, underFeet(dark));
    context.fillStyle = gradient;
    context.fillRect(0, 0, 128, 128);
  }
  const shadow = new Mesh(new PlaneGeometry(1.2, 0.86),
    new MeshBasicMaterial({ map: new CanvasTexture(canvas), transparent: true, depthWrite: false, toneMapped: false }));
  shadow.rotation.x = -Math.PI / 2;
  shadow.position.y = 0.004;
  return shadow;
}
