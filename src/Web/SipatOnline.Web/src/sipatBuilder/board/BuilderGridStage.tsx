import { isLocked } from '@/plans/offers';
import BuilderGrid from './BuilderGrid';
import type { BuilderFacts } from '@/sipatBuilder/builderFacts';
import type { Catalog } from '@/sipatBuilder/model';
import type { SipatBuilder } from '@/sipatBuilder/useSipatBuilder';

/** The board of the days, with what this training and who is on it allow. */
export default function BuilderGridStage({ builder, facts, catalog }: { builder: SipatBuilder; facts: BuilderFacts; catalog: Catalog }) {
  const { template, canEditThemes, ask, state, capabilities, mode, taste, ready, edits, issues, refreshContent, arriving, sendToDay, actions } = builder;
  const { sipat, days, opensByDay, busy, showIssues, setNotice } = state;
  const { company, fixed, watched } = mode;

  return <BuilderGrid held={fixed && !watched} undated={fixed && !!ready} onBuild={() => taste(true)} lacks={company && !watched ? { videos: isLocked(capabilities, 'videos'), games: isLocked(capabilities, 'games') } : undefined} locked={fixed || watched} readOnly={watched}
    onLocked={company && !watched ? ask : undefined} canCustomizeGrid={facts.canCustomizeGrid} canEditThemes={canEditThemes} catalog={catalog} days={days} issues={showIssues ? issues.days : undefined}
    onChange={edits.edit} onRemoveDay={edits.removeDay} opensByDay={opensByDay}
    onMore={() => void actions.editWeek()} moreDisabled={busy || days.length === 0}
    onEdit={watched ? undefined : () => { if (!busy) void actions.editWeek(); }}
    // every day has its own "Enviar vídeo", for a company that has its own videos (Diamante)
    arriving={arriving} onSendToDay={capabilities?.internalVideos && !watched ? (dayKey, files) => void sendToDay(dayKey, files) : undefined}
    // a game edited or duplicated from the board: its name and texts come again with the catalog
    onGamesChanged={async message => { await refreshContent(); setNotice(message); }}
    template={template} drawsOf={template || watched ? undefined : sipat?.id} />;
}
