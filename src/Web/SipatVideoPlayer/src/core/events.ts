import type { Delivery, FallbackReason } from './delivery';
import type { FlushReason, PlayerQualitySummary } from './quality';
import type { SourceQuality } from './sources';

/** Why a save is asked: the playback passed a quarter of the video ('milestone'), or the viewer paused, jumped back, hid the page, left or reached the end. */
export type SaveReason = 'milestone' | 'pause' | 'hidden' | 'leave' | 'seeked' | 'ended';
export interface WatchedRange { startMs: number; endMs: number }
export type PlayerErrorKind = 'network' | 'decode' | 'source';
export type PlayerEvent =
  | { type: 'range'; range: WatchedRange }
  | { type: 'save'; reason: SaveReason; positionMs: number; range: WatchedRange | null }
  | { type: 'seekBlocked' }
  | { type: 'checkpoint'; id: string }
  | { type: 'playing' } | { type: 'paused' } | { type: 'ended' }
  | { type: 'error'; kind: PlayerErrorKind }
  | { type: 'quality'; summary: PlayerQualitySummary; reason: FlushReason }
  | { type: 'qualityChange'; quality: SourceQuality; automatic: boolean }
  /** The same file is now asked by the other way (through our server, or back to the storage). Nothing for the viewer to see. */
  | { type: 'delivery'; delivery: Delivery; reason: FallbackReason };
/** Para 'save', a tela devolve uma Promise: true = salvo (o core avança o início da faixa). */
export type PlayerEventHandler = (event: PlayerEvent) => void | Promise<boolean>;
