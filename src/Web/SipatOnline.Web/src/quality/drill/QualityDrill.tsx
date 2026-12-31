import { useCallback } from 'react';
import { listQualityViewers, type CompanyPlaybackQuality, type PartAsked, type QualityCut, type QualityFilter, type QualityTrait, type QualityViewer } from '@/api';
import { unitColumn, whoColumn } from '@/collaborators/person/personColumns';
import { personKind, personStep } from '@/collaborators/person/personStep';
import { personView } from '@/collaborators/person/personView';
import { DrillPanel, type DrillView } from '@/drill/DrillPanel';
import { countColumn } from '@/drill/recordColumns';
import type { RecordColumn } from '@/drill/RecordTable';
import { ServerRecordList } from '@/drill/ServerRecordList';
import type { Drill } from '@/drill/useDrill';
import { connectionLabel, dayLabel, deliveryLabel, deviceLabel, formatPercent, qualityLabel } from '../qualityLabels';
import { cutOf, viewersKind } from './qualitySteps';

type Column = 'name' | 'unit' | 'sessions' | 'stalled' | 'neverStarted' | 'stalledTime';

const columns: readonly RecordColumn<QualityViewer, Column>[] = [
  whoColumn(), unitColumn,
  countColumn('sessions', 'Sessões', viewer => viewer.sessions), countColumn('stalled', 'Com travamento', viewer => viewer.stalled),
  { ...countColumn<QualityViewer, 'neverStarted'>('neverStarted', 'Não começaram', viewer => viewer.neverStarted), className: 'text-right tabular-nums max-sm:hidden' },
  { key: 'stalledTime', label: 'Tempo travado', by: viewer => viewer.stalledTimePercent, show: viewer => formatPercent(viewer.stalledTimePercent), first: 'descending', className: 'text-right tabular-nums max-sm:hidden' },
];

function Viewers({ companyId, sipatId, day, cut: { by, of, trouble }, onOpen }: { companyId: string; cut: QualityCut; onOpen: (viewer: QualityViewer) => void } & QualityFilter) {
  const read = useCallback((part: PartAsked) => listQualityViewers(companyId, { sipatId, day }, { by, of, trouble }, part), [companyId, sipatId, day, by, of, trouble]);
  return <ServerRecordList columns={columns} empty="Ninguém nestas sessões." find="Buscar por nome ou login" label="Quem assistiu" onOpen={onOpen} opens={viewer => viewer.person !== null} read={read} start={trouble === 'neverStarted' ? 'neverStarted' : 'stalled'} />;
}

const said: Record<Exclude<QualityTrait, 'video'>, { group: string; label: (key: string | null) => string }> = {
  connection: { group: 'Por conexão', label: connectionLabel },
  device: { group: 'Por aparelho', label: deviceLabel },
  quality: { group: 'Por qualidade', label: qualityLabel },
  day: { group: 'Por Dia', label: dayLabel },
  delivery: { group: 'Por caminho do vídeo', label: deliveryLabel },
  hour: { group: 'Por hora do dia', label: key => `${key}h` },
};

/** What the panel is called: the group of the chart, the video or the trouble. */
function titleOf({ by, of = null, trouble }: QualityCut, videos: CompanyPlaybackQuality['videos']): Omit<DrillView, 'body'> {
  if (by === 'video') return { title: videos.find(video => video.videoId === of)?.title ?? 'Vídeo', named: true, description: 'Quem assistiu' };
  if (by) return { title: said[by].label(of), description: said[by].group };
  if (trouble === 'stalled') return { title: 'Com travamento', description: 'Quem teve o vídeo travado' };
  if (trouble === 'neverStarted') return { title: 'Não começaram', description: 'Quem abriu um vídeo que não começou' };
  return { title: 'Vídeos assistidos', description: 'Quem assistiu' };
}

/** Who is behind the numbers of the video quality page and, of each person, the training to the last video. */
export default function QualityDrill({ drill, companyId, filter: { sipatId, day }, videos }: { drill: Drill; companyId: string; filter: QualityFilter; videos: CompanyPlaybackQuality['videos'] }) {
  const ofCut = (about: string): DrillView => {
    const cut = cutOf(about);
    return { ...titleOf(cut, videos), body: <Viewers companyId={companyId} cut={cut} day={day} onOpen={viewer => drill.open(personStep(viewer.id))} sipatId={sipatId} /> };
  };
  return <DrillPanel drill={drill} views={{ [viewersKind]: ofCut, [personKind]: about => personView(about, { companyId }) }} />;
}
