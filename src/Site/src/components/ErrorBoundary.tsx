import { Component, type ReactNode } from 'react';
import { button, stepTitle } from './ui';

type Props = { address: string; children: ReactNode };
type State = { failed: boolean; address: string };

/** What shows when a page of the site cannot be drawn, as when one of its pieces does not arrive: never a blank screen. */
export class ErrorBoundary extends Component<Props, State> {
  state: State = { failed: false, address: this.props.address };

  /** Another address is another try: the browser's "back" leaves the error behind. */
  static getDerivedStateFromProps({ address }: Props, state: State) {
    return address === state.address ? null : { failed: false, address };
  }

  static getDerivedStateFromError() {
    return { failed: true };
  }

  render() {
    if (!this.state.failed) return this.props.children;
    return (
      <main className="grid min-h-dvh place-items-center bg-canvas px-5">
        <div role="alert" className="flex max-w-[460px] flex-col items-start gap-5 rounded-[28px] bg-surface p-7 sm:p-9">
          <div>
            <h1 className={stepTitle}>Não foi possível abrir esta página</h1>
            <p className="mt-1.5 text-base leading-relaxed text-muted">Confira a internet e recarregue. Se o site acabou de ser atualizado, recarregar resolve.</p>
          </div>
          <div className="flex flex-wrap gap-3">
            <button type="button" onClick={() => window.location.reload()} className={button('signal')}>Recarregar</button>
            <a href="/" className={button('outline')}>Ir para o início</a>
          </div>
        </div>
      </main>
    );
  }
}
