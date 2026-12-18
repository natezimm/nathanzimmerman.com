import { describe, expect, it, vi } from 'vitest';
import { render, screen } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import NotFound from './NotFound';

describe('NotFound page', () => {
  it('logs the missing path and renders a link home', () => {
    const consoleError = vi
      .spyOn(console, 'error')
      .mockImplementation(() => {});

    render(
      <MemoryRouter initialEntries={['/missing']}>
        <NotFound />
      </MemoryRouter>
    );

    expect(consoleError).toHaveBeenCalledWith(
      '404 Error: User attempted to access non-existent route:',
      '/missing'
    );
    expect(screen.getByRole('link', { name: /Back to home/ })).toHaveAttribute(
      'href',
      '/'
    );

    consoleError.mockRestore();
  });

  it('marks the page noindex without a canonical link while it shows', () => {
    vi.spyOn(console, 'error').mockImplementation(() => {});
    const canonical = document.createElement('link');
    canonical.rel = 'canonical';
    canonical.href = 'https://nathanzimmerman.com/';
    document.head.appendChild(canonical);

    const { unmount } = render(
      <MemoryRouter initialEntries={['/missing']}>
        <NotFound />
      </MemoryRouter>
    );

    expect(document.title).toBe('Page not found · Nathan Zimmerman');
    expect(document.head.querySelector('meta[name="robots"]')).toHaveAttribute(
      'content',
      'noindex'
    );
    expect(document.head.querySelector('link[rel="canonical"]')).toBeNull();

    unmount();
    expect(document.head.querySelector('meta[name="robots"]')).toBeNull();
    expect(document.head.querySelector('link[rel="canonical"]')).not.toBeNull();
    canonical.remove();
    vi.restoreAllMocks();
  });
});
