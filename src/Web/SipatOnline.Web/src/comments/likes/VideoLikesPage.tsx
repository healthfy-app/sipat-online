import { useState } from 'react';
import { Page, PageHeader } from '@/components/ui/page';
import { useUnitScope } from '@/trainings/audience/unitScope';
import { LikesBoard, LikesPeriod } from './LikesBoard';

/** The likes of one company, for the operation inside it or, with none named, for its own administrator. */
export default function VideoLikesPage({ companyId = null }: { companyId?: string | null }) {
  const { place } = useUnitScope();
  const [period, setPeriod] = useState('');
  return (
    <Page>
      <PageHeader
        actions={<LikesPeriod onChange={setPeriod} value={period} />}
        // the likes are of the whole company: a unit chosen in the menu does not narrow them, and the page says so
        description={place === null ? 'Os vídeos que as pessoas desta empresa mais curtiram.' : 'Os vídeos que as pessoas desta empresa mais curtiram, em todas as unidades.'}
        title="Curtidas dos vídeos"
      />
      <LikesBoard companyId={companyId} period={period} />
    </Page>
  );
}
