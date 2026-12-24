import type { PlatformCourse } from '@/api';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardDescription, CardFooter, CardHeader, CardTitle } from '@/components/ui/card';
import { extrasSuffix, houseVideos, pluralize } from './courseFormat';

/** What the catalog will show of the training, with the way back to change it. */
export default function PublishDetailsCard({ course, title, description, gamificationEnabled, onReviewSettings }: {
  course: PlatformCourse; title: string; description: string; gamificationEnabled: boolean; onReviewSettings: () => void;
}) {
  const house = houseVideos(course.videos);
  const summary = [
    { term: 'Título', value: title ? <span data-no-translate>{title}</span> : 'Não informado' },
    { term: 'Descrição', value: description ? <span data-no-translate>{description}</span> : 'Sem descrição' },
    { term: 'Vídeos', value: pluralize(house.length, 'vídeo', 'vídeos') + extrasSuffix(course.videos.length - house.length) },
    { term: 'Gamificação', value: gamificationEnabled ? 'Ativada após os vídeos' : 'Desativada' },
  ];

  return (
    <Card aria-labelledby="course-publish-details-title" role="region">
      <CardHeader>
        <CardTitle id="course-publish-details-title">Detalhes do treinamento</CardTitle>
        <CardDescription>Resumo das informações que serão exibidas no catálogo.</CardDescription>
      </CardHeader>
      <CardContent className="py-1">
        <dl className="m-0 grid">
          {summary.map((row) => (
            <div className="grid grid-cols-[minmax(7rem,0.6fr)_minmax(0,1.4fr)] gap-3 border-b border-border py-3 last:border-0 max-sm:grid-cols-1 max-sm:gap-0.5" key={row.term}>
              <dt className="text-[0.6875rem] font-bold uppercase leading-loose tracking-[0.06em] text-muted-foreground">{row.term}</dt>
              <dd className="m-0 font-medium leading-normal [overflow-wrap:anywhere]">{row.value}</dd>
            </div>
          ))}
        </dl>
      </CardContent>
      <CardFooter>
        <Button onClick={onReviewSettings} variant="outline">Revisar configurações</Button>
      </CardFooter>
    </Card>
  );
}
