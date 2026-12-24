import { courseLessons as titlesOf } from '@/courseEditor/courseTrack';
import AudiencePicker from '@/trainings/audience/AudiencePicker';
import BuilderSetup from './BuilderSetup';
import type { SipatBuilder } from './useSipatBuilder';

/** A new training, before its board: when, how many days, what it starts from and who it is for. */
export default function BuilderSetupStage({ builder, canCopy }: { builder: SipatBuilder; canCopy: boolean }) {
  const { newAudience, unitScope, state, trainings, training, setTraining, setCopying, edits } = builder;
  const { asks: asksAudience, startsFor, audience, setAudience, registry: audienceRegistry, setRegistry: setAudienceRegistry } = newAudience;
  const { dayCount, name, setDayCount, limit, setLimit, setName, setStartDate, startDate, setOpensByDay, opensByDay } = state;

  return <BuilderSetup
    audience={asksAudience && (audienceRegistry
      ? <AudiencePicker canCreate={!unitScope.mine} key={startsFor ?? 'none'} onChange={setAudience} onRegistryChanged={setAudienceRegistry} registry={audienceRegistry} value={startsFor ? [{ unitId: startsFor, sectorId: null }] : null} whole={!unitScope.mine} />
      : <p className="m-0 text-sm text-muted-foreground">Carregando as unidades...</p>)}
    audienceSaid={!asksAudience || audience !== null}
    dayCount={dayCount} name={name} onDayCount={setDayCount} limit={limit} onLimit={setLimit} onName={setName} onStart={() => edits.start(training)}
    onStartDate={setStartDate} startDate={startDate}
    onOpensByDay={setOpensByDay} opensByDay={opensByDay}
    onCopy={canCopy ? () => setCopying(true) : undefined}
    // what it starts from says how its days open; it can be changed right below
    onTraining={id => { setTraining(id); const source = trainings.find(item => item.id === id); if (source) setOpensByDay(source.opensByDay === true); }} training={training}
    trainings={trainings.map(item => ({ id: item.id, title: item.title, titles: titlesOf(item).length }))} />;
}
