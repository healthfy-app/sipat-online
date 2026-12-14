import { errorText } from '../components/ui';

/** What came of something the buyer asked of the payment. A refusal is red; "not yet" is only news, and is told calmly. */
export interface Said { text: string; calm?: boolean }

export function Answer({ said }: { said: Said | null }) {
  if (!said) return null;
  return said.calm
    ? <p role="status" className="text-sm leading-relaxed font-semibold text-muted motion-safe:animate-caption">{said.text}</p>
    : <p role="alert" className={errorText}>{said.text}</p>;
}
