import { Button } from '@/components/ui/button';
import { DialogActions } from '@/components/ui/dialog';

/** Someone the action on many could not be done to, and why. `mark` is how the name is kept out of the translation. */
interface LeftOut { id: string; name: string; reason: string; mark?: true | 'name' }

/**
 * Who was left out of an action on many people, each with the reason: the body of the dialog that says it. The dialog is
 * of who uses it, so that the one the action was asked in stays open and only changes what it says.
 */
export function LeftOutList({ people, onClose }: { people: LeftOut[]; onClose: () => void }) {
  return <div className="grid gap-4">
    <ul className="m-0 grid max-h-72 list-none gap-2 overflow-y-auto p-0">
      {people.map(person => <li className="grid rounded-md bg-muted px-3 py-2 text-sm" key={person.id}>
        <strong data-no-translate={person.mark ?? true}>{person.name}</strong><span className="text-muted-foreground">{person.reason}</span>
      </li>)}
    </ul>
    <DialogActions><Button data-autofocus onClick={onClose}>Entendi</Button></DialogActions>
  </div>;
}
