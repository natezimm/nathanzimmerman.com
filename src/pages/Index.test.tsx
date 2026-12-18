import { describe, it, expect } from 'vitest';
import { render, screen, waitFor } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import Index from './Index';
import { ThemeProvider } from '@/contexts/ThemeContext';

describe('Index page', () => {
  it('renders the main sections', async () => {
    render(
      <MemoryRouter>
        <ThemeProvider>
          <Index />
        </ThemeProvider>
      </MemoryRouter>
    );

    expect(
      screen.getByRole('heading', { name: /Hi, my name is Nathan/ })
    ).toBeInTheDocument();

    await waitFor(
      () => {
        expect(
          screen.getByRole('heading', { name: /Featured projects/ })
        ).toBeInTheDocument();
      },
      { timeout: 5000 }
    );
    await waitFor(
      () => {
        expect(
          screen.getByRole('heading', { name: /About me/ })
        ).toBeInTheDocument();
      },
      { timeout: 5000 }
    );
  });
});
