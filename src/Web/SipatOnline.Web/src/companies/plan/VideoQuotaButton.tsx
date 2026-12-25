import { HardDrive } from 'lucide-react';
import { useState } from 'react';
import { Button } from '@/components/ui/button';
import { formatBytes } from '@/courseEditor/courseFormat';
import { useCompanyVideoRoom } from '@/companies/useCompanyVideoRoom';
import VideoQuotaDialog from './VideoQuotaDialog';

/** How much of the company's room for videos is taken, for the operator: it opens the window where the room is changed. */
export default function VideoQuotaButton({ companyId }: { companyId: string }) {
  const { room, failed, reload } = useCompanyVideoRoom(companyId);
  const [open, setOpen] = useState(false);
  if (failed) return <span className="text-sm text-destructive" role="alert">Não foi possível ler o espaço de vídeos.</span>;
  if (!room) return <span className="text-sm text-muted-foreground">Carregando...</span>;
  return <>
    <Button className={room.usedBytes >= room.quotaBytes ? 'border-warning/50 text-warning' : undefined} onClick={() => setOpen(true)} size="sm" variant="outline">
      <HardDrive /> {`${formatBytes(room.usedBytes)} de ${formatBytes(room.quotaBytes)}`}
    </Button>
    {open && <VideoQuotaDialog companyId={companyId} onChanged={() => { setOpen(false); reload(); }} onClose={() => setOpen(false)} room={room} />}
  </>;
}
