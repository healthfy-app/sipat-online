import carlos from './people/carlos-lima.webp';
import maria from './people/maria-souza.webp';
import paula from './people/paula-rocha.webp';

/**
 * The people of the example company with the character each has in the platform: the very character the platform draws
 * (learning/buddy in src/Web), in the example company's colours, cut at the shoulders. They are the three of the real
 * podium beside the ranking (podio-ranking.webp).
 */
const portraits = { 'Carlos Lima': carlos, 'Paula Rocha': paula, 'Maria Souza': maria } as const;
export type Person = keyof typeof portraits;
export const isPerson = (name: string): name is Person => name in portraits;

export function Portrait({ person, className }: { person: Person; className?: string }) {
  return <img src={portraits[person]} alt="" width={392} height={392} decoding="async" className={className} />;
}
