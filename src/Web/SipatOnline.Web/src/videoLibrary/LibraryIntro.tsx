import { DoneNote, ErrorNote, WarningNote } from '@/components/ui/note';
import { EmptyState, PageHeader } from '@/components/ui/page';
import { planOf, whereItIs } from '@/plans/offers';
import TasteBanner from '@/plans/TasteBanner';

type Props = {
  company: boolean;
  tasting: boolean;
  /** The company's plan sends no videos of its own, and there is nothing to try either. */
  outOfPlan: boolean;
  hasVideos: boolean;
  error: string;
  notice: string;
};

/** The top of the library: what it is, how the last thing done went and what the company's plan allows. */
export default function LibraryIntro({ company, tasting, outOfPlan, hasVideos, error, notice }: Props) {
  return <>
    {tasting && <TasteBanner lock="videos" />}
    <PageHeader
      description={company
        ? 'Os vídeos da sua empresa, só para ela. Depois de enviados, entram na lista de vídeos dos seus treinamentos.'
        : 'Os vídeos da plataforma. Depois de enviados, entram nos treinamentos e na lista de vídeos das empresas.'}
      eyebrow={company ? 'Só da sua empresa' : 'Acervo da plataforma'} title={company ? 'Vídeos da empresa' : 'Biblioteca de vídeos'} />
    <ErrorNote>{error}</ErrorNote>
    <DoneNote>{notice}</DoneNote>

    {outOfPlan && <EmptyState description={`Enviar vídeos da própria empresa faz parte do plano ${planOf('videos')}. Fale com a operação para mudar de plano.`} title={`Disponível ${whereItIs('videos')}`} />}
    {/* a company that came down from the plan still finds (and may delete) the videos it sent */}
    {tasting && hasVideos && <WarningNote className="font-normal">{`Os vídeos que a sua empresa já enviou continuam aqui, fora dos treinamentos novos. Para voltar a usá-los e enviar outros, faça upgrade para o ${planOf('videos')}.`}</WarningNote>}
  </>;
}
