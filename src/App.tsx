import { lazy, Suspense } from 'react';
import { LazyMotion, domAnimation } from 'framer-motion';
import { Toaster } from 'sonner';
import { BrowserRouter, Routes, Route } from 'react-router-dom';
import { ThemeProvider } from '@/contexts/ThemeContext';
import { ErrorBoundary } from '@/components/ErrorBoundary';
import Index from './pages/Index';
import NotFound from './pages/NotFound';

const ProjectDetail = lazy(() => import('./pages/ProjectDetail'));
const Privacy = lazy(() => import('./pages/Privacy'));

/** The routes, shared by the browser app and the build-time prerender (src/entry-server.tsx). */
export const AppRoutes = () => (
  <ThemeProvider>
    {/* Components animate with `m`, not `motion`, which would pull in drag and layout code no
        page uses. `strict` throws when one slips in. */}
    <LazyMotion features={domAnimation} strict>
      <Toaster />
      <ErrorBoundary>
        <Routes>
          <Route path="/" element={<Index />} />
          <Route
            path="/projects/:slug"
            element={
              <Suspense fallback={null}>
                <ProjectDetail />
              </Suspense>
            }
          />
          <Route
            path="/privacy"
            element={
              <Suspense fallback={null}>
                <Privacy />
              </Suspense>
            }
          />
          <Route path="*" element={<NotFound />} />
        </Routes>
      </ErrorBoundary>
    </LazyMotion>
  </ThemeProvider>
);

const App = () => (
  <BrowserRouter>
    <AppRoutes />
  </BrowserRouter>
);

export default App;
