import { DoubleSide, Mesh, MeshBasicMaterial, PlaneGeometry, Vector3, type Scene } from 'three';
import { height } from '../body/measures';
import { stageColors as colors } from './stageColors';

/** Confetti in the colors of the app, thrown from above the character's head. */
export function addConfetti(scene: Scene) {
  const confettiShape = new PlaneGeometry(0.09, 0.05);
  const confettiColors = [colors.mint, colors.gold, colors.white, colors.gold];
  const confetti = Array.from({ length: 70 }, (_, index) => {
    const piece = new Mesh(confettiShape, new MeshBasicMaterial({ color: confettiColors[index % confettiColors.length], side: DoubleSide, transparent: true }));
    piece.visible = false;
    scene.add(piece);
    return { piece, speed: new Vector3(), turn: new Vector3(), life: 0 };
  });

  return {
    burst() {
      confetti.forEach(item => {
        item.piece.visible = true;
        item.piece.position.set((Math.random() - 0.5) * 0.3, height + 0.1, (Math.random() - 0.5) * 0.3);
        const angle = Math.random() * Math.PI * 2;
        const push = 0.5 + Math.random() * 1.3;
        item.speed.set(Math.cos(angle) * push, 1.6 + Math.random() * 2.2, Math.sin(angle) * push * 0.6);
        item.turn.set(Math.random() * 10 - 5, Math.random() * 10 - 5, Math.random() * 10 - 5);
        item.life = 1.5 + Math.random() * 0.8;
        (item.piece.material as MeshBasicMaterial).opacity = 1;
      });
    },
    fall(elapsed: number) {
      confetti.forEach(item => {
        if (item.life <= 0) return;
        item.life -= elapsed;
        item.speed.y -= 6 * elapsed;
        item.speed.multiplyScalar(1 - 1.2 * elapsed);
        item.piece.position.addScaledVector(item.speed, elapsed);
        item.piece.rotation.x += item.turn.x * elapsed;
        item.piece.rotation.y += item.turn.y * elapsed;
        item.piece.rotation.z += item.turn.z * elapsed;
        (item.piece.material as MeshBasicMaterial).opacity = Math.min(1, item.life * 2);
        if (item.life <= 0) item.piece.visible = false;
      });
    },
  };
}
