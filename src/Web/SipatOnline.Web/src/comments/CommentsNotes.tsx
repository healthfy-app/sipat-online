import { partnerActing, type CommentDesk } from '@/api';
import { WarningNote } from '@/components/ui/note';
import { planOf } from '@/plans/offers';
import Enabled from './CommentsEnabled';

/** What the company's plan and switch mean for the comments, and the switch itself for who answers for the company. */
export function CommentsNotes({ desk, mine, onTry, onChanged }: {
  desk: CommentDesk | null;
  mine: boolean;
  onTry?: () => void;
  onChanged: (enabled: boolean) => void;
}) {
  return <>
    {desk?.inPlan === false && <WarningNote>{`O plano desta empresa não tem comentários: os participantes não veem nem escrevem. O que já foi escrito continua aqui e volta se ela for para o ${planOf('comments')}.`}</WarningNote>}
    {desk && desk.inPlan !== false && mine && !desk.enabled && <WarningNote>Os comentários estão desligados na sua empresa: ninguém lê nem escreve. Quem liga é o administrador.</WarningNote>}
    {desk && desk.inPlan !== false && !mine && !partnerActing() && <Enabled enabled={desk.enabled} onTry={onTry} onChanged={onChanged} />}
  </>;
}
