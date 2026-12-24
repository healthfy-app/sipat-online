import { colors } from '@/ui/colors';

// The textures of the card, the same of the signup screens.

/** A tile drawn at the device's own pixels, repeated at `size` pixels of the card. */
function tile(context: CanvasRenderingContext2D, scale: number, { width, height, view }: { width: number; height: number; view: [number, number] },
  draw: (tile: CanvasRenderingContext2D) => void): CanvasPattern | null {
  const canvas = document.createElement('canvas');
  canvas.width = Math.round(width * scale);
  canvas.height = Math.round(height * scale);
  const inside = canvas.getContext('2d');
  if (!inside) return null;
  inside.scale(canvas.width / view[0], canvas.height / view[1]);
  draw(inside);
  const pattern = context.createPattern(canvas, 'repeat');
  pattern?.setTransform?.(new DOMMatrix().scale(1 / scale));
  return pattern;
}

/** The checker plate of the signup's floor: raised lozenges, each one across the next, the light on their upper edge. */
export function plate(context: CanvasRenderingContext2D, scale: number): CanvasPattern | null {
  return tile(context, scale, { width: 72, height: 72, view: [40, 40] }, inside => {
    for (const [x, y, turn] of [[10, 10, -45], [30, 10, 45], [10, 30, 45], [30, 30, -45]]) {
      inside.save();
      inside.translate(x, y);
      inside.rotate((turn * Math.PI) / 180);
      inside.lineWidth = 0.9;
      inside.beginPath(); inside.moveTo(-8, 0); inside.quadraticCurveTo(0, -3.6, 8, 0); inside.quadraticCurveTo(0, 3.6, -8, 0); inside.closePath();
      inside.fillStyle = 'rgba(255,255,255,0.5)'; inside.fill();
      inside.beginPath(); inside.moveTo(-8, 0); inside.quadraticCurveTo(0, -3.6, 8, 0);
      inside.strokeStyle = colors.white; inside.stroke();
      inside.beginPath(); inside.moveTo(-8, 0); inside.quadraticCurveTo(0, 3.6, 8, 0);
      inside.strokeStyle = 'rgba(0,0,0,0.8)'; inside.stroke();
      inside.restore();
    }
  });
}

/** The fine braided waves of an identity card, as the band of the signup's badge has them. */
export function guilloche(context: CanvasRenderingContext2D, scale: number): CanvasPattern | null {
  const [lines, height, rows] = [11, 26, 2];
  return tile(context, scale, { width: 103, height: 89, view: [60, height * rows] }, inside => {
    inside.strokeStyle = colors.white;
    inside.lineWidth = 0.55;
    // the rows above and below are drawn too, so the tiles meet without a seam
    for (let row = 0; row < rows + 2; row++) {
      const middle = (row - 1) * height + height / 2;
      const shift = row % 2 === 0 ? 0 : 15;
      for (let index = 0; index < lines; index++) {
        const swing = Math.cos((Math.PI * index) / (lines - 1)) * height * 0.95;
        inside.beginPath();
        inside.moveTo(-60 + shift, middle);
        for (let wave = 0; wave < 5; wave++) {
          const x = -60 + shift + wave * 30;
          inside.quadraticCurveTo(x + 15, middle + (wave % 2 === 0 ? -swing : swing), x + 30, middle);
        }
        inside.stroke();
      }
    }
  });
}
