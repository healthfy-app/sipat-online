import { Component, type ErrorInfo, type ReactNode } from 'react';
import { useLocation } from 'react-router-dom';
import { Button } from '@/components/ui/button';
import { cn } from '@/lib/utils';
import { reportClientError } from '@/lib/telemetry';

type Props = {
  /** Where the person is: another place is another try. */
  address?: string;
  /** Around the whole app, the message takes the screen; around a page, the menu stays beside it. */
  full?: boolean;
  children: ReactNode;
};
type State = { failed: boolean; address?: string };

/** What shows when a screen cannot be drawn, as when one of its pieces does not arrive: never a blank page. */
export class ErrorBoundary extends Component<Props, State> {
  state: State = { failed: false, address: this.props.address };

  static getDerivedStateFromProps({ address }: Props, state: State) {
    return address === state.address ? null : { failed: false, address };
  }

  static getDerivedStateFromError() {
    return { failed: true };
  }

  // the browser's "back" leaves the error behind where no router is left to say the address changed
  private forget = () => this.setState({ failed: false });

  componentDidMount() {
    window.addEventListener('popstate', this.forget);
  }

  componentWillUnmount() {
    window.removeEventListener('popstate', this.forget);
  }

  // a caught error no longer reaches the window, which is where the reports are taken from
  componentDidCatch(error: Error, info: ErrorInfo) {
    reportClientError({ kind: 'error', message: error.message, stack: error.stack ?? info.componentStack ?? undefined });
  }

  render() {
    if (!this.state.failed) return this.props.children;
    const { full } = this.props;
    const Frame = full ? 'main' : 'div';
    return (
      <Frame className={cn('grid place-items-center p-4 text-foreground', full ? 'min-h-dvh bg-background' : 'py-12')}>
        <div className="grid w-full max-w-md gap-3 rounded-xl bg-card p-8 shadow-card" role="alert">
          <h1 className="m-0 text-2xl font-semibold leading-tight tracking-tight">Não foi possível abrir esta página</h1>
          <p className="m-0 text-muted-foreground">Confira a internet e tente de novo. Se o portal acabou de ser atualizado, tentar de novo resolve.</p>
          {/* a reload, not a second drawing: a piece that did not arrive is only asked for again this way */}
          <div className="mt-2 flex flex-wrap gap-2">
            <Button onClick={() => window.location.reload()}>Tentar de novo</Button>
            <Button asChild variant="outline"><a href="/">Voltar ao início</a></Button>
          </div>
        </div>
      </Frame>
    );
  }
}

/** The boundary around a page inside the portal: going to another one clears the error. */
export function PageBoundary({ children }: { children: ReactNode }) {
  return <ErrorBoundary address={useLocation().key}>{children}</ErrorBoundary>;
}
