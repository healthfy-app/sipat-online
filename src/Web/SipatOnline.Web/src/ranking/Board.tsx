import { AnimatePresence, motion } from 'motion/react';
import { Confetti } from './Confetti';
import { PodiumPlace } from './PodiumPlace';
import { groupEntry, personEntry, type Shown } from './rankingEntry';
import { RankingMessage } from './RankingMessage';
import { MoreDots, RankingRow } from './RankingRow';
import { plural, whole } from './rankingText';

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
  const listed = entries.slice(podium.length);
  const rows = listed;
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
      {rows.length > 0 && <ol aria-label={podium.length ? 'Demais colocados' : 'Colocados'} className="m-0 list-none overflow-hidden rounded-3xl bg-white p-0 py-1.5 text-(--rank-ink) shadow-[0_28px_56px_-30px_rgb(0_0_0/80%)]">
        {rows.map((entry, index) => {
          const previous = index === 0 ? podium[podium.length - 1] : rows[index - 1];
          const jumped = !!previous && entry.position !== previous.position + 1;
          return <RankingRow best={best} entry={entry} first={index === 0} index={index} jumped={jumped} key={entry.key} mine={mine} more={more && previous ? () => more(previous.position) : undefined} people={people} reduced={reduced} />;
        })}
        {/* more people below the last one shown */}
        {more && rows.length > 0 && rows[rows.length - 1].position < ranking.ranked && <MoreDots onClick={() => more(rows[rows.length - 1].position)} />}
      </ol>}
      <p className="m-0 text-center text-sm text-white/55">
        {people
          ? `${plural(ranking.ranked, 'pessoa', 'pessoas')} no ranking${ranking.participants ? ` · ${whole(Math.max(0, ranking.participants - ranking.ranked))} ainda sem pontos` : ''}`
          : plural(ranking.ranked, head.by === 'unit' ? 'unidade' : 'setor', head.by === 'unit' ? 'unidades' : 'setores')}
      </p>
    </motion.div>
  </AnimatePresence>;
}
