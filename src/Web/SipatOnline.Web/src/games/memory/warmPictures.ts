import type { GameModule } from '@/api';

/** Asks for the pictures of the pairs ahead of the game: when a card is turned, its picture is already here. */
export function warmPictures({ content }: Pick<GameModule, 'content'>) {
  for (const pair of content?.pairs ?? []) if (pair.imageUrl) new Image().src = pair.imageUrl;
}
