/** What somebody wrote, and the video it is about when the list is of more than one. */
export function Quote({ words, video }: { words: string | null; video?: string }) {
  return (
    <span className="grid min-w-0 gap-0.5">
      {words && <span className="line-clamp-4 leading-relaxed whitespace-pre-wrap [overflow-wrap:anywhere]" data-no-translate>“{words}”</span>}
      {video && <span className="text-xs text-muted-foreground [overflow-wrap:anywhere]" data-no-translate>{video}</span>}
    </span>
  );
}
