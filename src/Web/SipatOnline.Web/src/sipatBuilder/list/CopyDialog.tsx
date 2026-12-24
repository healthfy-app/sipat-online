import type { PlatformCourse, SipatEvent, SipatPlanSummary } from '@/api';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';
import { pluralize } from '@/courseEditor/courseFormat';
import { courseLessons as titlesOf } from '@/courseEditor/courseTrack';
import { phaseLabel, sipatPhase } from '@/sipatBuilder/sipatPhase';

/** Where the days can be copied from: the other trainings and the operation's templates. */
export default function CopyDialog({ template, sources, templateSources, plans, onCopy, onTemplate, onClose }: {
  template: boolean; sources: SipatEvent[]; templateSources: PlatformCourse[]; plans: SipatPlanSummary[];
  onCopy: (sipatId: string) => void; onTemplate: (source: PlatformCourse) => void; onClose: () => void;
}) {
  return (
  <Dialog description="Escolha o treinamento de onde vêm os assuntos. Os dias são copiados para este rascunho e as datas ficam em aberto." onClose={onClose} title="Duplicar de outro treinamento">
    <div className="grid max-h-[60vh] gap-4 overflow-auto">
    {sources.length > 0 && <section className="grid gap-2">
    <h3 className="m-0 text-xs font-semibold uppercase tracking-[0.06em] text-muted-foreground">{template ? 'Treinamentos' : 'Da empresa'}</h3>
    <ul className="m-0 grid list-none gap-2 p-0">
      {sources.map(item => {
        const plan = plans.find(entry => entry.sipatEventId === item.id);
        return <li key={item.id}>
          <button className="flex w-full items-center justify-between gap-3 rounded-lg border border-border bg-card px-3 py-2.5 text-left hover:border-primary" onClick={() => onCopy(item.id)} type="button">
            <span className="grid"><strong className="text-sm" data-no-translate>{item.title}</strong>
              <span className="text-xs text-muted-foreground">{new Date(item.startsAt).getUTCFullYear()} · {plan ? `${pluralize(plan.days, 'dia', 'dias')} · ${pluralize(plan.videos, 'vídeo', 'vídeos')}` : ''}</span></span>
            <Badge variant={phaseLabel[sipatPhase(item, plan?.days ?? 0)].variant}>{phaseLabel[sipatPhase(item, plan?.days ?? 0)].text}</Badge>
          </button>
        </li>;
      })}
    </ul>
    </section>}
    {templateSources.length > 0 && <section className="grid gap-2">
      <h3 className="m-0 text-xs font-semibold uppercase tracking-[0.06em] text-muted-foreground">Templates da operação</h3>
      <ul className="m-0 grid list-none gap-2 p-0">
        {templateSources.map(item => <li key={item.id}>
          <button className="flex w-full items-center justify-between gap-3 rounded-lg border border-border bg-card px-3 py-2.5 text-left hover:border-primary" onClick={() => onTemplate(item)} type="button">
            <span className="grid"><strong className="text-sm" data-no-translate>{item.title}</strong>
              <span className="text-xs text-muted-foreground">{pluralize(titlesOf(item).length, 'dia', 'dias')} · {pluralize(item.videos.length, 'vídeo', 'vídeos')}</span></span>
            <Badge variant="outline">Template</Badge>
          </button>
        </li>)}
      </ul>
    </section>}
    </div>
    <DialogActions><Button onClick={onClose} variant="outline">Cancelar</Button></DialogActions>
  </Dialog>
  );
}
