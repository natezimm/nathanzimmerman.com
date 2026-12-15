import { Component, type ErrorInfo, type ReactNode } from 'react';
import { isChunkLoadError } from '@/lib/isChunkLoadError';

const RELOAD_KEY = 'reloaded-for-chunk';

const reloadedOnce = () => {
  try {
    return sessionStorage.getItem(RELOAD_KEY) === location.pathname;
  } catch {
    return true; // Without storage there is no way to tell, so don't risk a reload loop.
  }
};

const markReloaded = () => {
  try {
    sessionStorage.setItem(RELOAD_KEY, location.pathname);
  } catch {
    // Covered by reloadedOnce returning true.
  }
};

type Props = {
  children: ReactNode;
  /** For an optional section: on any error, render nothing and leave the rest of the page alone. */
  quiet?: boolean;
};
type State = { failed: boolean };

/**
 * Keeps a render error from blanking the whole site. A chunk that failed to load after a deploy reloads
 * the page once, which fetches the new build; anything else shows a short message with a reload button.
 */
export class ErrorBoundary extends Component<Props, State> {
  state: State = { failed: false };

  static getDerivedStateFromError(): State {
    return { failed: true };
  }

  componentDidCatch(error: unknown, info: ErrorInfo) {
    if (!this.props.quiet && isChunkLoadError(error) && !reloadedOnce()) {
      markReloaded();
      location.reload();
      return;
    }
    console.error('Render error', error, info.componentStack);
  }

  render() {
    if (!this.state.failed) return this.props.children;
    if (this.props.quiet) return null;

    return (
      <div
        role="alert"
        className="flex min-h-screen items-center justify-center bg-background px-4 text-center text-foreground"
      >
        <div className="space-y-4">
          <h1 className="text-3xl font-bold font-heading">
            Something went wrong
          </h1>
          <p className="text-muted-foreground">
            The page didn&apos;t load properly. Reloading usually fixes it.
          </p>
          <button
            type="button"
            onClick={() => location.reload()}
            className="inline-flex min-h-11 items-center rounded-full bg-primary px-6 font-medium text-primary-foreground"
          >
            Reload the page
          </button>
        </div>
      </div>
    );
  }
}
