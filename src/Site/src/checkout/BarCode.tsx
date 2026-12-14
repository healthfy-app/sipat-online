import { useMemo } from 'react';

/** Which of the five strokes of each digit are wide, in the code of every Brazilian boleto (interleaved 2 of 5). */
const wide = ['00110', '10001', '01001', '11000', '00101', '10100', '01100', '00011', '10010', '01010'];
/** A wide stroke is three narrow ones. */
const strokes = (digit: string) => Array.from(wide[Number(digit)], stroke => (stroke === '1' ? 3 : 1));

/**
 * The bar code of a boleto, to be read off the screen by the bank's app. The digits go in pairs, one in the bars and the
 * other in the gaps between them. Always dark on white, as the QR Code of a Pix, and the paper around it is its margin.
 */
export function BarCode({ digits }: { digits: string }) {
  const { path, width } = useMemo(() => {
    // the start, each pair of digits, and the end: bar and gap by turns
    const widths = [1, 1, 1, 1];
    for (let at = 0; at < digits.length; at += 2) {
      const gaps = strokes(digits[at + 1]);
      strokes(digits[at]).forEach((bar, index) => widths.push(bar, gaps[index]));
    }
    widths.push(3, 1, 1);
    let x = 0;
    let path = '';
    widths.forEach((width, index) => {
      if (index % 2 === 0) path += `M${x} 0h${width}v1h-${width}z`;
      x += width;
    });
    return { path, width: x };
  }, [digits]);
  return (
    <svg viewBox={`0 0 ${width} 1`} preserveAspectRatio="none" role="img" aria-label="Código de barras do boleto" className="h-16 w-full max-w-[608px]">
      <path d={path} fill="black" />
    </svg>
  );
}
