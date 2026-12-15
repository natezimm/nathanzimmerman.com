import { afterEach, describe, expect, it, vi } from 'vitest';
import { render, screen } from '@testing-library/react';
import { isChunkLoadError } from '@/lib/isChunkLoadError';
import { ErrorBoundary } from './ErrorBoundary';

const Throws = ({ error }: { error: Error }): never => {
  throw error;
};

const chunkError = new TypeError(
  'Failed to fetch dynamically imported module: https://nathanzimmerman.com/assets/ProjectDetail-abc.js'
);

describe('ErrorBoundary', () => {
  const reload = vi.fn();

  const stubLocation = () =>
    vi.spyOn(window, 'location', 'get').mockReturnValue({
      ...window.location,
      pathname: '/projects/wheelhouse/',
      reload,
    });

  afterEach(() => {
    vi.restoreAllMocks();
    reload.mockReset();
    sessionStorage.clear();
  });

  it('recognizes a chunk that failed to load', () => {
    expect(isChunkLoadError(chunkError)).toBe(true);
    expect(isChunkLoadError(new Error('Cannot read properties of null'))).toBe(
      false
    );
  });

  it('shows a reload message instead of a blank page', () => {
    vi.spyOn(console, 'error').mockImplementation(() => {});
    render(
      <ErrorBoundary>
        <Throws error={new Error('boom')} />
      </ErrorBoundary>
    );

    expect(screen.getByRole('alert')).toHaveTextContent('Something went wrong');
    expect(
      screen.getByRole('button', { name: 'Reload the page' })
    ).toBeInTheDocument();
  });

  it('reloads once for a missing chunk, then shows the message', () => {
    vi.spyOn(console, 'error').mockImplementation(() => {});
    stubLocation();

    const { unmount } = render(
      <ErrorBoundary>
        <Throws error={chunkError} />
      </ErrorBoundary>
    );
    expect(reload).toHaveBeenCalledTimes(1);
    unmount();

    render(
      <ErrorBoundary>
        <Throws error={chunkError} />
      </ErrorBoundary>
    );
    expect(reload).toHaveBeenCalledTimes(1);
    expect(screen.getByRole('alert')).toBeInTheDocument();
  });

  it('renders nothing for a quiet section', () => {
    vi.spyOn(console, 'error').mockImplementation(() => {});
    stubLocation();
    const { container } = render(
      <ErrorBoundary quiet>
        <Throws error={chunkError} />
      </ErrorBoundary>
    );

    expect(container).toBeEmptyDOMElement();
    expect(reload).not.toHaveBeenCalled();
  });
});
