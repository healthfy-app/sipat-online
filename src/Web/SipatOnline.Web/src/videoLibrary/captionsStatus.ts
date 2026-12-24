import { addDays, brasiliaToday } from '@/access/dates';
import type { CaptionProgress } from '@/api';
import { pluralize } from '@/courseEditor/courseFormat';
import { brasiliaShortDay, brasiliaTime } from '@/lib/format';

/** Workers AI said "not now": the whole queue waits, and the strip says so and until when. */
export const heldUntil = (progress: CaptionProgress) => (progress.heldUntil ? new Date(progress.heldUntil) : null);

/** The line under the bar: what the queue is doing, or why it is not. */
export function captionsStatus(progress: CaptionProgress): string {
  if (!progress.configured) return 'Desligadas: falta configurar a chave do Workers AI da Cloudflare.';
  if (progress.paused) return progress.currentVideoId ? `Pausando: termina "${progress.currentTitle ?? 'o vídeo atual'}" e para.` : 'Pausadas. Nenhum vídeo novo é legendado até você retomar.';
  const held = heldUntil(progress);
  if (held) return progress.heldDaily
    ? `Parada: acabou a cota gratuita do dia do Workers AI. Legendas, traduções e dublagens voltam sozinhas ${resumeText(held)}.`
    : `Parada: o Workers AI pediu um tempo. A fila volta sozinha ${resumeText(held)}.`;
  if (progress.currentVideoId) return `${doingNow(progress.currentLanguage)}: ${progress.currentTitle ?? 'um vídeo'}`;
  if (progress.asked > 0) return `${pluralize(progress.asked, 'vídeo', 'vídeos')} na fila`;
  return progress.autoCaption && progress.waiting > 0
    ? 'Legendando a biblioteca aos poucos, um vídeo por vez.'
    : 'Selecione vídeos e use "Legendar" para gerar as legendas.';
}

function doingNow(language: CaptionProgress['currentLanguage']) {
  if (language?.startsWith('dub:')) return 'Dublando agora';
  return language ? 'Traduzindo agora' : 'Legendando agora';
}

/** When the queue goes on: "às 21:01" today, "amanhã às 21:01", or the date further away. */
function resumeText(at: Date): string {
  const time = brasiliaTime(at);
  const day = brasiliaToday(at);
  if (day === brasiliaToday()) return `às ${time}`;
  if (day === addDays(brasiliaToday(), 1)) return `amanhã às ${time}`;
  return `em ${brasiliaShortDay(at)} às ${time}`;
}
