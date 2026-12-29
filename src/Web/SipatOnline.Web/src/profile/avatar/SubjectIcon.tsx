import type { ReactNode } from 'react';
import type { Subject } from './subjects';

/**
 * What each subject is, in a drawing for who does not stop to read: always the same head, with only the part that
 * changes in full colour.
 */
const face = 'M8 14a8 8 0 0 1 16 0v4.4a8 8 0 0 1-16 0z';
const hair = 'M6.6 15.6C5.4 8 10 3.8 16 3.8S26.6 8 25.4 15.6c-1.1-2.5-2.5-4.1-4.5-5-3 1.5-7 1.9-10.1 1.3-1.7.8-3.2 2-4.2 3.7z';
const ears = <><circle cx="7.3" cy="17" r="2.1" /><circle cx="24.7" cy="17" r="2.1" /></>;
const faint = (shapes: ReactNode) => <g opacity="0.34">{shapes}</g>;

const drawings: Record<Subject['id'], ReactNode> = {
  skin: <><path d={face} />{ears}{faint(<path d={hair} transform="translate(0 -1.2)" />)}</>,
  hair: <>{faint(<><path d={face} />{ears}</>)}<path d={hair} /></>,
  face: <>{faint(<><path d={face} />{ears}<path d={hair} /></>)}<circle cx="12.7" cy="16.4" r="1.5" /><circle cx="19.3" cy="16.4" r="1.5" />
    <path d="M12.3 20.5q3.7 3.3 7.4 0" fill="none" stroke="currentColor" strokeLinecap="round" strokeWidth="1.9" /></>,
  beard: <>{faint(<><path d={face} />{ears}</>)}<path d="M8 17.2c1.3 1.2 2.6 1.7 3.9 1.5 1.3-.8 2.7-.9 4.1-.1 1.4-.8 2.8-.7 4.1.1 1.3.2 2.6-.3 3.9-1.5v1.6a8 8.4 0 0 1-16 0zm5.3 4.1q2.7 1.7 5.4 0-2.7-.6-5.4 0z" fillRule="evenodd" /></>,
  glasses: <>{faint(<><path d={face} />{ears}</>)}<g fill="none" stroke="currentColor" strokeLinecap="round" strokeWidth="2"><circle cx="11.8" cy="16.6" r="3.4" /><circle cx="20.2" cy="16.6" r="3.4" /><path d="M15.2 16q.8-.6 1.6 0M8.4 15.8 6.2 15M23.6 15.8l2.2-.8" /></g></>,
  clothes: <path d="M11.2 5.6 4.3 9.2a1 1 0 0 0-.4 1.3l2.2 4.7a1 1 0 0 0 1.2.5l1.9-.6v10.5a1.2 1.2 0 0 0 1.2 1.2h11.2a1.2 1.2 0 0 0 1.2-1.2V15.1l1.9.6a1 1 0 0 0 1.2-.5l2.2-4.7a1 1 0 0 0-.4-1.3l-6.9-3.6c-1.1 1.9-2.7 2.8-4.8 2.8s-3.7-.9-4.8-2.8z" />,
};

export function SubjectIcon({ id, className }: { id: Subject['id']; className?: string }) {
  return <svg aria-hidden="true" className={className} fill="currentColor" viewBox="0 0 32 32">{drawings[id]}</svg>;
}
