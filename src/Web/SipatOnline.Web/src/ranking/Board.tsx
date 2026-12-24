import { AnimatePresence, motion } from 'motion/react';
import { Confetti } from './Confetti';
import { PodiumPlace } from './PodiumPlace';
import { groupEntry, personEntry, type Shown } from './rankingEntry';
import { RankingCount } from './RankingCount';
import { RankingList } from './RankingList';
import { RankingMessage } from './RankingMessage';

/** The podium and the list: the first ten and, further down, the participant with their neighbours. */
export function Board({ ranking, reduced, more }: {
  ranking: Shown; reduced: boolean;
  /** Opens more of the list, after the position given: what the dots do. */
  more?: (after: number) => void;
}) {
  const { head } = ranking;
  const people = head.by === 'people';
  const entries = people ? (ranking.people ?? []).map(personEntry) : (ranking.groups ?? []).map(groupEntry);
  const view = `${head.by}-${head.scope}-${head.period}`;
  const podium = entries.length >= 3 && entries[2].position === 3 ? entries.slice(0, 3) : [];
  const rows = entries.slice(podium.length);
  const best = Math.max(1, people ? 0 : ranking.best ?? entries[0]?.value ?? 0);
  // how the participant's own row is marked
  const mine = people ? 'você' : head.by === 'unit' ? 'sua unidade' : 'seu setor';
  // someone of the podium is the participant: the page celebrates it, once per view
  const onPodium = people && podium.some(entry => entry.mine);

  if (entries.length === 0) {
    return <RankingMessage icon text={head.period === 'today'
      ? 'Ninguém pontuou hoje ainda. Conclua um jogo marcado com o troféu e abra o placar do dia.'
      : 'Ninguém pontuou ainda. Conclua um jogo marcado com o troféu e seja a primeira pessoa do ranking.'}
      title="O placar está esperando por você" />;
  }

  return <AnimatePresence initial mode="wait">
    <motion.div animate={{ opacity: 1 }} className="relative grid gap-5" exit={{ opacity: 0, transition: { duration: 0.12 } }} initial={reduced ? false : { opacity: 0 }} key={view}>
      {onPodium && !reduced && <Confetti />}
      {podium.length === 3 && <ol aria-label="Os três primeiros" className="m-0 grid list-none grid-cols-[1fr_1.12fr_1fr] items-end gap-2 p-0 pt-8 sm:gap-3">
        {[podium[1], podium[0], podium[2]].map(entry => <PodiumPlace entry={entry} key={entry.key} mine={mine} people={people} reduced={reduced} />)}
      </ol>}
      {rows.length > 0 && <RankingList best={best} mine={mine} more={more} people={people} podium={podium} ranked={ranking.ranked} reduced={reduced} rows={rows} />}
      <RankingCount ranking={ranking} />
    </motion.div>
  </AnimatePresence>;
}
