import { useSeason } from './useSeason';

/** What the gear of the brand wears: a Santa hat at Christmas and a small firework at New Year. Its box holds it. */
export function SeasonMark() {
  const season = useSeason();
  if (season === 'natal') return <SantaHat />;
  return season === 'ano-novo' ? <Firework /> : null;
}

function SantaHat() {
  return (
    <svg aria-hidden="true" viewBox="0 0 64 46" className="pointer-events-none absolute -top-[21%] -left-[12%] w-[86%] -rotate-[19deg] overflow-visible">
      <path className="fill-coral-475" d="M8.5 35C9.6 21.6 17.6 5.4 32 4.6c12.6-.7 21.6 6.6 24.6 17.2-4.6-3.7-9-4.7-11.4-2.6 2.2 4.6 3 10.2 2.9 15.8z" />
      <path className="fill-coral-618" d="M45.2 19.2c-2.6 2.3-3.4 6.4-2.8 15.8h5.7c.1-5.6-.7-11.2-2.9-15.8z" />
      <rect x="4.5" y="30.5" width="47" height="10.5" rx="5.25" className="fill-white stroke-moss-89" />
      <circle cx="57" cy="24.6" r="6" className="fill-white stroke-moss-89" />
    </svg>
  );
}

/** The rays of the firework, one for each tooth of the gear, by their angle. */
const rays = [0, 45, 90, 135, 180, 225, 270, 315];

/** It opens once, right after the year turned on the board, and stays. */
function Firework() {
  return (
    <svg aria-hidden="true" viewBox="0 0 24 24" className="pointer-events-none absolute -top-[15%] -right-[22%] w-[52%] overflow-visible motion-safe:animate-burst">
      {rays.map(angle => (
        <g key={angle} transform={`rotate(${angle} 12 12)`} className="fill-signal-deep stroke-signal-deep dark:fill-signal dark:stroke-signal">
          <path d="M12 8.4V3.4" strokeWidth="1.7" strokeLinecap="round" />
          <circle cx="12" cy="0.4" r="0.9" stroke="none" />
          <path d="M12 7.6V5.9" strokeWidth="1.3" strokeLinecap="round" transform="rotate(22.5 12 12)" />
        </g>
      ))}
    </svg>
  );
}
