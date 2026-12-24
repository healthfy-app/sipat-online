import { cn } from '../lib/cn';
import type { Way } from './ways';
import { texts, type WayText } from './wayTexts';

/** The ways to pay, side by side, one of them chosen. */
export function WayOptions({ ways, way, onWay, disabled }: { ways: Way[]; way: Way; onWay: (way: Way) => void; disabled: boolean }) {
  return (
    <fieldset disabled={disabled} className={cn('grid min-w-0 gap-3', ways.length > 2 ? 'sm:grid-cols-3' : 'sm:grid-cols-2')}>
      <legend className="sr-only">Forma de pagamento</legend>
      {ways.map(item => <Option key={item} text={texts[item]} tall={ways.length > 2} checked={item === way} onChoose={() => onWay(item)} />)}
    </fieldset>
  );
}

/**
 * One way to pay, as a box that is the whole target of the click: a real radio button, so the arrows of the keyboard
 * choose too. Three side by side are narrow, so each stands its text under the icon ("tall"); on a phone all are lines.
 */
function Option({ text: { icon: Icon, title, detail }, tall, checked, onChoose }: { text: WayText; tall: boolean; checked: boolean; onChoose: () => void }) {
  return (
    <label className={cn('group flex cursor-pointer items-start gap-3.5 rounded-[20px] border-[1.5px] border-line-strong bg-surface p-4 transition-[border-color,background-color,box-shadow] duration-150 hover:bg-canvas has-checked:border-brand has-checked:bg-mint-50 has-focus-visible:ring-4 has-focus-visible:ring-brand/15 has-disabled:cursor-default has-disabled:opacity-60',
      tall && 'sm:flex-wrap')}>
      <input type="radio" name="forma-de-pagamento" checked={checked} onChange={onChoose} className="sr-only" />
      <Icon aria-hidden="true" className="mt-0.5 size-6 shrink-0 text-brand" />
      <span className={cn('flex min-w-0 flex-col gap-0.5', tall && 'sm:order-last sm:w-full')}>
        <span className="text-base font-extrabold">{title}</span>
        <span className="text-sm text-muted">{detail}</span>
      </span>
      <span aria-hidden="true" className="mt-0.5 ml-auto grid size-5 shrink-0 place-items-center rounded-full border-[1.5px] border-line-strong transition-colors duration-150 group-has-checked:border-brand group-has-checked:bg-brand">
        <span className="size-2 scale-0 rounded-full bg-surface transition-[scale] duration-150 ease-out group-has-checked:scale-100" />
      </span>
    </label>
  );
}
