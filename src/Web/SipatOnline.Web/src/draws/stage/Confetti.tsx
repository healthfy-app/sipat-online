import { useEffect, useRef } from 'react';
import { prefersReducedMotion } from '@/games/gameKit';

/** The paper's colours: the company's light colour, the gold of the prizes, white and mint. */
const papers = ['bg-(--rank-tint)', 'bg-signal', 'bg-white', 'bg-mint'];

/**
 * Paper thrown from the top of the screen each time `burst` changes (a winner shows), with Web Animations and no style
 * sheet of its own. Nothing is thrown where movement is not welcome.
 */
export function Confetti({ burst, pieces = 80 }: { burst: number; pieces?: number }) {
  const box = useRef<HTMLDivElement>(null);
  useEffect(() => {
    const root = box.current;
    if (!root || burst === 0 || prefersReducedMotion() || typeof root.animate !== 'function') return undefined;
    const thrown = Array.from({ length: pieces }, (_, index) => {
      const piece = document.createElement('span');
      const size = 6 + Math.random() * 8;
      piece.className = `absolute -top-5 rounded-[2px] ${papers[index % papers.length]}`;
      piece.style.left = `${Math.random() * 100}%`;
      piece.style.width = `${size}px`;
      piece.style.height = `${size * 0.45}px`;
      root.appendChild(piece);
      const drift = (Math.random() - 0.5) * 320;
      piece.animate([
        { transform: 'translate(0,0) rotate(0deg)', opacity: 1 },
        { transform: `translate(${drift}px, ${window.innerHeight + 40}px) rotate(${720 * (Math.random() - 0.5) * 2}deg)`, opacity: 0.9 },
      ], { duration: 2400 + Math.random() * 1800, delay: Math.random() * 300, easing: 'cubic-bezier(.2,.6,.4,1)', fill: 'forwards' });
      return piece;
    });
    const clear = window.setTimeout(() => thrown.forEach(piece => piece.remove()), 4800);
    return () => { window.clearTimeout(clear); thrown.forEach(piece => piece.remove()); };
  }, [burst, pieces]);
  return <div aria-hidden="true" className="pointer-events-none fixed inset-0 z-[60] overflow-hidden" ref={box} />;
}
