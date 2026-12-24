import { formatBytes } from '@/courseEditor/courseFormat';
import { isActive, isMoving, type UploadItem, type UploadStatus } from './uploadQueue';

const order: Record<UploadStatus, number> = {
  uploading: 0, finishing: 0, preparing: 0, retrying: 1, offline: 1, paused: 2, waiting: 3, failed: 4, canceled: 5, done: 6,
};

function formatRemaining(seconds: number): string {
  if (!Number.isFinite(seconds) || seconds <= 0) return '';
  if (seconds < 60) return 'menos de 1 min';
  const minutes = Math.round(seconds / 60);
  if (minutes < 60) return `cerca de ${minutes} min`;
  const hours = Math.floor(minutes / 60);
  const rest = minutes % 60;
  return rest ? `cerca de ${hours} h ${rest} min` : `cerca de ${hours} h`;
}

export function percent(item: UploadItem) {
  if (item.status === 'done') return 100;
  return item.totalBytes > 0 ? Math.min(100, Math.floor((item.sentBytes / item.totalBytes) * 100)) : 0;
}

export function statusText(item: UploadItem): string {
  const progress = `${percent(item)}% de ${formatBytes(item.totalBytes)}`;
  switch (item.status) {
    case 'waiting': return item.resumed ? 'Na fila · continua de onde parou' : `Na fila · ${formatBytes(item.totalBytes)}`;
    case 'preparing': return item.resumed ? 'Conferindo o que já foi enviado…' : 'Preparando…';
    case 'uploading': return item.speed > 0 ? `${progress} · ${formatBytes(item.speed)}/s` : progress;
    case 'finishing': return 'Finalizando…';
    case 'retrying': return item.error ?? 'Tentando de novo…';
    case 'offline': return 'Sem internet · continua quando voltar';
    case 'paused': return `Pausado · ${progress}`;
    case 'done': return 'Enviado · a conversão termina no servidor';
    case 'canceled': return 'Cancelado';
    case 'failed': return item.error ?? 'Não foi possível enviar.';
  }
}

/** The two lines at the head: what is going on and how far, or how it ended. */
function trayWords({ listed, online, active, allPaused, done, failed, counted, overall, sentBytes, totalBytes, speed, remaining }: {
  listed: number; online: boolean; active: number; allPaused: boolean; done: number; failed: number; counted: number;
  overall: number; sentBytes: number; totalBytes: number; speed: number; remaining: string;
}) {
  const title = active > 0
    ? !online ? 'Sem internet'
      : allPaused ? 'Envio pausado'
        : `Enviando ${Math.min(done + 1, counted)} de ${counted} ${counted === 1 ? 'vídeo' : 'vídeos'}`
    : listed === 0 ? 'Envio interrompido'
      : failed > 0 ? `${failed} ${failed === 1 ? 'vídeo não foi enviado' : 'vídeos não foram enviados'}`
        : `${done} ${done === 1 ? 'vídeo enviado' : 'vídeos enviados'}`;
  const detail = active > 0
    ? !online ? 'O envio continua sozinho quando a conexão voltar.'
      : [`${Math.floor(overall)}%`, `${formatBytes(sentBytes)} de ${formatBytes(totalBytes)}`, speed > 0 ? `${formatBytes(speed)}/s` : '', remaining]
        .filter(Boolean).join(' · ')
    : listed === 0 ? 'Escolha os arquivos de novo para continuar.'
      : failed > 0 ? `${done} enviados. Os outros podem ser tentados de novo.`
        : 'Ficam prontos na biblioteca quando a conversão terminar.';
  return { title, detail };
}

/** What the panel says about the whole queue: the counts, how far it is and the words of its head. */
export function trayView(items: UploadItem[], online: boolean) {
  const counted = items.filter((item) => item.status !== 'canceled');
  const done = items.filter((item) => item.status === 'done').length;
  const failed = items.filter((item) => item.status === 'failed').length;
  const active = items.filter((item) => isActive(item.status)).length;
  const moving = items.filter((item) => isMoving(item.status)).length;
  const paused = items.filter((item) => item.status === 'paused').length;
  const totalBytes = counted.reduce((sum, item) => sum + item.totalBytes, 0);
  const sentBytes = counted.reduce((sum, item) => sum + (item.status === 'done' ? item.totalBytes : item.sentBytes), 0);
  const speed = items.reduce((sum, item) => sum + (item.status === 'uploading' ? item.speed : 0), 0);
  const remainingBytes = items.filter((item) => isActive(item.status)).reduce((sum, item) => sum + item.totalBytes - item.sentBytes, 0);
  const overall = totalBytes > 0 ? Math.min(100, (sentBytes / totalBytes) * 100) : 0;
  const remaining = speed > 0 && moving > 0 ? formatRemaining(remainingBytes / speed) : '';
  const sorted = [...items].sort((a, b) => order[a.status] - order[b.status]);
  const allPaused = active > 0 && paused === active;

  const { title, detail } = trayWords({ listed: items.length, online, active, allPaused, done, failed, counted: counted.length, overall, sentBytes, totalBytes, speed, remaining });
  const tone = !online && active > 0 ? 'warning' : failed > 0 && active === 0 ? 'error' : 'ok';

  return { counted, done, failed, active, moving, overall, sorted, allPaused, title, detail, tone };
}

export type TrayView = ReturnType<typeof trayView>;
