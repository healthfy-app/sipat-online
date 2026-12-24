import { pluralize } from '@/courseEditor/courseFormat';

/** Who the action is about. The name is missing for someone chosen on another page of the list. */
export interface AccountTarget { id: string; displayName?: string }

export interface AccountDialogProps {
  people: AccountTarget[];
  onClose: () => void;
  /** Something changed: the message for the page, which reloads its list. */
  onDone: (message: string) => void;
}

/** Who a dialog is about, under its title: the name, or how many. */
export const named = (people: AccountTarget[], singular: string, plural: string) =>
  (people.length === 1 && people[0].displayName ? <span data-no-translate>{people[0].displayName}</span> : pluralize(people.length, singular, plural));
