import type { ParticipantRanking, RankingGroup, RankingPerson } from '@/api';

export type Shown = Exclude<ParticipantRanking, { visible: false }>;

/** What a place on the podium or a row of the list shows, whether it is a person, a sector or a unit. */
export interface Entry {
  key: string; position: number; name: string; detail: string | null; value: number; mine: boolean;
  /** People only: the stars they made. */
  stars?: number;
  /** People only: the picture they chose. */
  picture?: string | null;
  /** The three of the podium only: the character they chose. */
  avatar?: string | null;
  /** Sectors and units only: how many of their people played. */
  players?: number; members?: number;
}

export const personEntry = (person: RankingPerson): Entry => ({
  key: `${person.position}-${person.name}`, position: person.position, name: person.name,
  detail: [person.sector, person.unit].filter(Boolean).join(' · ') || null, value: person.points, mine: person.isMe, stars: person.stars,
  picture: person.picture, avatar: person.avatar,
});
export const groupEntry = (group: RankingGroup): Entry => ({
  key: `${group.position}-${group.name}-${group.within ?? ''}`, position: group.position, name: group.name, detail: group.within,
  value: group.average, mine: !!group.isMine, players: group.players, members: group.members,
});
