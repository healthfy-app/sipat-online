import { useEffect, useState } from 'react';
import { certificateColors } from './certificateColors';

const { ink, green, muted, hairline } = certificateColors;
// the same made-up contents as the sample PDF
const sampleCourses = ['Segurança em primeiro lugar', 'Ergonomia no dia a dia', 'Saúde e bem-estar', 'Prevenção de acidentes', 'Primeiros socorros'];

/** The certificate drawn with the same measures as the PDF (A4 standing, 595 × 842 points), so what is seen here is what is issued. */
export default function CertificatePreview({ companyName, cover, emblem, footer, logo }: {
  companyName: string; cover: string | null; emblem: string | null; footer: string | null; logo: string | null;
}) {
  // the text starts under the logos, the cover or the emblem
  // the cover is as tall as its own shape asks for at the full width, up to 140, as in the PDF
  const [size, setSize] = useState<{ source: string; height: number } | null>(null);
  useEffect(() => {
    if (!cover) return;
    let current = true;
    const picture = new Image();
    picture.onload = () => {
      if (current && picture.naturalWidth > 0) setSize({ source: cover, height: Math.min(140, (523 * picture.naturalHeight) / picture.naturalWidth) });
    };
    picture.src = cover;
    return () => { current = false; };
  }, [cover]);
  const coverHeight = cover && size?.source === cover ? size.height : 140;
  const raised = 140 - coverHeight;
  const top = !cover ? 150 : (emblem ? 230 : 200) - raised / 2;
  const footerPicture = footer ?? (cover ? logo : null);
  const year = new Date().getFullYear();
  // a line of text whose top is at `y`, as the PDF places it
  const line = (y: number, size: number, fill: string, content: string, weight = 400) => (
    <text fill={fill} fontSize={size} fontWeight={weight} textAnchor="middle" x={297.5} y={y + size}>{content}</text>
  );
  // the page standing has room for these five names in one column, in every layout
  const list = { size: 13, columns: 1 };
  const rowHeight = list.size + 6;
  const mark = list.size + 7;
  const columnWidth = Math.max(...sampleCourses.map((name) => name.length)) * list.size * 0.54 + mark;
  const perColumn = Math.ceil(sampleCourses.length / list.columns);
  const gap = 28;
  const listLeft = 297.5 - (list.columns * columnWidth + (list.columns - 1) * gap) / 2;
  const listTop = top + 246 + 18;
  return (
    <svg aria-label="Prévia do certificado" className="block size-full" data-testid="certificate-preview" role="img" viewBox="0 0 595 842">
      <defs><clipPath id="certificate-emblem-clip"><circle cx={297.5} cy={168 - raised} r={34} /></clipPath></defs>
      <rect fill="white" height={842} width={595} />
      {cover && <image height={coverHeight} href={cover} preserveAspectRatio="xMidYMid slice" width={523} x={36} y={28} />}

      {!cover && <>
        {logo && <image height={58} href={logo} preserveAspectRatio="xMaxYMid meet" width={180} x={375} y={50} />}
        {emblem && <image height={58} href={emblem} width={58} x={268.5} y={50} />}
      </>}
      {cover && emblem && <>
        <circle cx={297.5} cy={168 - raised} fill="white" r={38} />
        <image clipPath="url(#certificate-emblem-clip)" height={68} href={emblem} width={68} x={263.5} y={134 - raised} />
      </>}

      {line(top, 20, ink, 'Certificado de')}
      {line(top + 24, 34, ink, 'Participação', 700)}
      {line(top + 78, 12, muted, 'Este certificado reconhece que')}
      {line(top + 98, 24, ink, 'Maria Aparecida da Silva', 700)}
      {line(top + 146, 12, ink, `da empresa ${companyName}, participou do treinamento`)}
      {line(top + 178, 16, green, `SIPAT ${year}`, 700)}
      {line(top + 216, 11, muted, `Realizado de 09/11/${year} a 13/11/${year}, com 50 min de conteúdo.`)}
      {line(top + 246, 8, green, 'CONTEÚDOS CONCLUÍDOS', 700)}
      {sampleCourses.map((name, index) => {
        const x = listLeft + Math.floor(index / perColumn) * (columnWidth + gap);
        const middle = listTop + (index % perColumn) * rowHeight + rowHeight / 2;
        return (
          <g key={name}>
            <circle cx={x + list.size / 2} cy={middle} fill={green} r={list.size / 2} />
            <polyline fill="none" stroke="white" strokeLinecap="round" strokeLinejoin="round" strokeWidth={1.3}
              points={`${x + list.size * 0.27},${middle + list.size * 0.02} ${x + list.size * 0.44},${middle + list.size * 0.19} ${x + list.size * 0.74},${middle - list.size * 0.18}`} />
            <text dominantBaseline="central" fill={ink} fontSize={list.size} x={x + mark} y={middle}>{name}</text>
          </g>
        );
      })}

      <line stroke={hairline} strokeWidth={0.6} x1={48} x2={547} y1={706} y2={706} />
      <text fill={muted} fontSize={8} x={48} y={726}>EMITIDO EM</text>
      <text fill={ink} fontSize={12} x={48} y={743}>13/11/{year}</text>
      <text fill={muted} fontSize={8} textAnchor="end" x={547} y={726}>IDENTIFICADOR</text>
      <text fill={ink} fontSize={9} textAnchor="end" x={547} y={743}>00000000-0000-0000-0000-000000000000</text>
      {footerPicture && <image height={42} href={footerPicture} width={200} x={197.5} y={760} />}
      <text fill={muted} fontSize={9} textAnchor="middle" x={297.5} y={821}>
        SIPAT Online · Documento de participação, sem assinatura ou habilitação profissional presumida.
      </text>
    </svg>
  );
}
