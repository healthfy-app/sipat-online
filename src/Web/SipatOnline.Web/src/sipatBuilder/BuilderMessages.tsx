import { Undo2 } from 'lucide-react';
import { Link } from 'react-router-dom';
import { Button, buttonVariants } from '@/components/ui/button';
import { EmptyState } from '@/components/ui/page';
import { pluralize } from '@/courseEditor/courseFormat';
import PlanStrip from '@/plans/PlanStrip';
import TasteBanner from '@/plans/TasteBanner';
import type { BuilderMode } from './builderMode';

/** What the page has to say above the board: ended, failed, what is missing, the demonstration, a board still empty. */
export default function BuilderMessages({ mode, error, issues, emptyDraft, noSubjects, basePath, onLeaveTaste }: {
  mode: BuilderMode; error: string;
  /** What is missing, shown after a save or publish attempt. */
  issues: { name: string | null; days: Record<number, string[]> } | null;
  emptyDraft: boolean; noSubjects: boolean; basePath: string; onLeaveTaste: () => void;
}) {
  const { company, held, tasting, watched, cancelled } = mode;
  return <>
    {cancelled && <p className="m-0 rounded-md bg-muted px-3 py-2 text-sm text-muted-foreground" role="status">Este treinamento está encerrado: os participantes não o veem.{!held && !watched && ' Você pode editá-lo; para publicar de novo, reative-o na lista de treinamentos.'}</p>}
    {error && <p className="m-0 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">{error}</p>}
    {issues && <p className="m-0 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">
      {issues.name ? 'Dê um nome ao treinamento. ' : ''}
      {Object.keys(issues.days).length > 0 && `${pluralize(Object.keys(issues.days).length, 'dia precisa', 'dias precisam')} de ajuste antes de salvar. Eles estão marcados em vermelho na grade.`}
    </p>}
    {tasting
      ? <div className="grid gap-3">
        <TasteBanner lock="grid" text="Monte à vontade: arraste os vídeos, mude o nome, as datas e os dias. É uma demonstração e nada fica salvo; para publicar do seu jeito, é só fazer o upgrade." />
        <Button className="justify-self-start" onClick={onLeaveTaste} variant="outline"><Undo2 /> Sair da demonstração</Button>
      </div>
      : company && <PlanStrip />}
    {emptyDraft && <EmptyState action={<Link className={buttonVariants({ variant: 'outline' })} to={basePath}>Ver os outros treinamentos</Link>}
      description="Os dias e os vídeos deste treinamento ainda estão sendo montados. Assim que ficarem prontos, eles aparecem aqui." title="Em preparação pela SIPAT Online" />}
    {noSubjects && !held && <p className="m-0 rounded-md bg-warning-soft px-3 py-2 text-sm text-warning" role="status">O acervo ainda não tem assuntos publicados. Peça à operação para publicar os assuntos.</p>}
  </>;
}
