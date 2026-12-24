import { createRoot, hydrateRoot } from 'react-dom/client';
import App from './App.tsx';
import './index.css';

const root = document.getElementById('root')!;

// The homepage arrives prerendered (scripts/prerender-routes.mjs), so it is
// hydrated. The other pages are prerendered as a head only, and vite preview
// falls back to the homepage's file, so any other route renders from scratch.
if (window.location.pathname === '/' && root.hasChildNodes()) {
  hydrateRoot(root, <App />);
} else {
  root.replaceChildren();
  createRoot(root).render(<App />);
}
