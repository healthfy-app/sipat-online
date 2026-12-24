import { partnerActing, type CommentView, type ModeratedComment } from '@/api';

/** What can be done about one comment by who is looking at it. */
export function moderationOf(item: ModeratedComment, view: CommentView, operation: boolean) {
  const reported = view === 'reported';
  const person = item.mayMute ?? (!item.fromOperation && !item.mine);
  const removable = !item.removed && !reported && (item.mayModerate ?? true);
  // who was reported does not decide about it
  const decides = !(reported && item.mine);
  const release = operation && item.removed && item.preserved;
  const menu = !partnerActing() && decides && (person || removable || release);
  return { reported, person, removable, decides, release, menu };
}
