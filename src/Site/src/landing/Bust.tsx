/**
 * A participant's character, drawn flat for the site: the same skin tones, hair colours and outfits the platform's
 * 3D editor offers (learning/buddy in src/Web), in the company's colour. No face: the site shows the idea, the
 * platform shows the character.
 */
export const tones = ['#F6D2B4', '#E6AC82', '#C58A5E', '#8F5A3C', '#5E382A'];
export const hairs = ['#C49A5C', '#8B5633', '#4E2F20', '#2A1B15', '#15100E'];
export type Outfit = 'fabrica' | 'escritorio';

const paint = 'transition-[fill] duration-500 ease-out';
const swap = 'transition-[opacity,translate] duration-500 ease-out';

export function Bust({ tone, hair, outfit, company = '#14694b', className }: { tone: number; hair: number; outfit: Outfit; company?: string; className?: string }) {
  const skin = tones[tone];
  const hairColour = hairs[hair];
  const factory = outfit === 'fabrica';
  return (
    <svg viewBox="0 0 160 180" aria-hidden="true" className={className}>
      <path d="M12 180 C14 146 40 126 80 126 C120 126 146 146 148 180 Z" className={paint} style={{ fill: factory ? company : '#1f2f2a' }} />
      <g className={swap} style={{ opacity: factory ? 0 : 1, translate: factory ? '0 6px' : '0 0' }}>
        <path d="M62 126 L80 160 L98 126 Z" fill="#f4f7f5" />
        <path d="M62 126 L71 146 L80 132 Z M98 126 L89 146 L80 132 Z" fill="#dfe7e3" />
        <rect x="103" y="148" width="18" height="22" rx="3" style={{ fill: company }} />
        <rect x="106" y="155" width="12" height="3" rx="1.5" fill="#ffffff" opacity="0.85" />
      </g>
      <g className={swap} style={{ opacity: factory ? 1 : 0, translate: factory ? '0 0' : '0 6px' }}>
        <path d="M28 180 C29 160 36 146 50 136 L64 132 L64 180 Z M132 180 C131 160 124 146 110 136 L96 132 L96 180 Z" fill="#ffd166" />
        <rect x="30" y="160" width="34" height="6" fill="#e8eef0" opacity="0.9" />
        <rect x="96" y="160" width="34" height="6" fill="#e8eef0" opacity="0.9" />
        <circle cx="80" cy="152" r="8" fill="#ffffff" />
        <circle cx="80" cy="152" r="4" style={{ fill: company }} />
      </g>
      <rect x="67" y="98" width="26" height="36" rx="12" className={paint} style={{ fill: skin }} />
      <rect x="67" y="98" width="26" height="14" fill="#000000" opacity="0.08" />
      <ellipse cx="46" cy="78" rx="6" ry="9" className={paint} style={{ fill: skin }} />
      <ellipse cx="114" cy="78" rx="6" ry="9" className={paint} style={{ fill: skin }} />
      <ellipse cx="80" cy="72" rx="34" ry="39" className={paint} style={{ fill: skin }} />
      <path d="M46 72 C43 40 61 30 80 30 C100 30 118 40 114 72 C108 56 96 50 80 50 C64 50 52 56 46 72 Z" className={paint} style={{ fill: hairColour }} />
      <path d="M46 66 C46 76 47 84 49 90 L53 90 L52 66 Z M114 66 C114 76 113 84 111 90 L107 90 L108 66 Z" className={paint} style={{ fill: hairColour }} />
      <g className={swap} style={{ opacity: factory ? 1 : 0, translate: factory ? '0 0' : '0 -14px' }}>
        <path d="M42 60 C42 32 60 20 80 20 C100 20 118 32 118 60 Z" fill="#ffd166" />
        <rect x="76" y="21" width="8" height="38" rx="4" fill="#000000" opacity="0.07" />
        <rect x="33" y="56" width="94" height="9" rx="4.5" fill="#e0a100" />
      </g>
    </svg>
  );
}
