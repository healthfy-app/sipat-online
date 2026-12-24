import { CylinderGeometry, Mesh, MeshStandardMaterial, TorusGeometry, type Scene } from 'three';
import { stageColors as colors } from './stageColors';

/** The platform of a training: a white round card with a mint edge and one marker for each day, lit as the days are done. */
export function addPlatform(scene: Scene, days: { done: number; total: number }, platform?: { base: string; rim: string }) {
  const markers: { part: Mesh; paint: MeshStandardMaterial; size: number; speed: number }[] = [];
  const paint = (done: number, pop: boolean) => markers.forEach((marker, index) => {
    const lit = index < done;
    if (pop && lit && marker.paint.color.getHex() !== colors.gold) marker.speed += 9;
    marker.paint.color.set(lit ? colors.gold : 0xcfd8d4);
    marker.paint.emissive.set(lit ? 0x5a4300 : 0x000000);
  });
  const top = new Mesh(new CylinderGeometry(1.3, 1.2, 0.26, 56), new MeshStandardMaterial({ color: colors.white, roughness: 0.85, metalness: 0 }));
  top.position.y = -0.13;
  top.receiveShadow = true;
  scene.add(top);
  const base = new Mesh(new CylinderGeometry(1.45, 1.35, 0.16, 56), new MeshStandardMaterial({ color: platform?.base ?? colors.action, roughness: 0.7, metalness: 0 }));
  base.position.y = -0.34;
  scene.add(base);
  const edge = new Mesh(new TorusGeometry(1.3, 0.035, 10, 72), new MeshStandardMaterial({ color: platform?.rim ?? colors.mint, roughness: 0.5, metalness: 0 }));
  edge.rotation.x = Math.PI / 2;
  scene.add(edge);
  const count = days.total >= 1 && days.total <= 7 ? days.total : 0;
  for (let index = 0; index < count; index += 1) {
    const angle = (index - (count - 1) / 2) * 0.4;
    const paint = new MeshStandardMaterial({ color: 0xcfd8d4, roughness: 0.6, metalness: 0 });
    const part = new Mesh(new CylinderGeometry(0.11, 0.11, 0.05, 24), paint);
    part.position.set(Math.sin(angle) * 1.02, 0.025, Math.cos(angle) * 1.02);
    scene.add(part);
    markers.push({ part, paint, size: 1, speed: 0 });
  }
  paint(days.done, false);

  return {
    paint,
    /** A marker gives a little hop when it lights; while the character is still coming, they ripple one after the other. */
    hop(step: number, now: number, coming: boolean) {
      markers.forEach((marker, index) => {
        marker.speed += (-160 * (marker.size - 1) - 9 * marker.speed) * step;
        marker.size += marker.speed * step;
        const ripple = !coming ? 0 : Math.max(0, Math.sin(now / 170 - index * 0.8));
        marker.part.scale.set(marker.size, 1 + (marker.size - 1) * 3 + ripple * 2.2, marker.size);
      });
    },
  };
}
