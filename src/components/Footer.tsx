import { useSyncExternalStore } from 'react';
import { Activity, ArrowUp } from 'lucide-react';
import { Link } from 'react-router-dom';
import { Github, Linkedin } from '@/components/shared/BrandIcons';

const noUpdates = () => () => {};

/**
 * The homepage is prerendered at build time, so its HTML carries the build's year. Hydration renders that
 * same year (__BUILD_YEAR__), so a visit in a later year still matches the HTML, then switches to this year.
 */
const useCurrentYear = () =>
  useSyncExternalStore(
    noUpdates,
    () => new Date().getFullYear(),
    () => __BUILD_YEAR__
  );

const Footer = () => {
  const year = useCurrentYear();

  return (
    <footer className="relative bg-background py-12">
      {/* Glow along the top edge */}
      <div
        aria-hidden="true"
        className="absolute inset-x-0 top-0 h-px bg-gradient-to-r from-transparent via-sky-500/60 dark:via-sky-400/60 to-transparent"
      />

      <div className="container px-4 mx-auto">
        <div className="max-w-6xl mx-auto flex flex-col items-center gap-6 text-center">
          <button
            type="button"
            onClick={() => window.scrollTo({ top: 0 })}
            aria-label="Back to top"
            className="group flex items-center justify-center w-11 h-11 rounded-full border border-edge-strong bg-surface text-muted-foreground hover:text-foreground hover:border-brand/60 transition-all duration-300 shadow-sm"
          >
            <ArrowUp className="w-5 h-5 transition-transform duration-300 group-hover:-translate-y-0.5" />
          </button>

          <p className="text-sm text-muted-foreground">
            © {year} Nathan Zimmerman. Built with React & Tailwind. Thanks for
            stopping by.
          </p>

          <Link
            to="/privacy/"
            className="text-xs text-muted-foreground underline-offset-4 hover:text-primary hover:underline"
          >
            Privacy
          </Link>

          <div className="flex items-center justify-center gap-2">
            <a
              href="https://github.com/natezimm"
              target="_blank"
              rel="noopener noreferrer"
              className="inline-flex items-center justify-center w-11 h-11 rounded-full text-muted-foreground hover:text-primary hover:bg-accent/60 transition-colors"
              aria-label="GitHub"
            >
              <Github className="w-5 h-5" />
            </a>
            <a
              href="https://www.linkedin.com/in/zimmermannathan"
              target="_blank"
              rel="noopener noreferrer"
              className="inline-flex items-center justify-center w-11 h-11 rounded-full text-muted-foreground hover:text-primary hover:bg-accent/60 transition-colors"
              aria-label="LinkedIn"
            >
              <Linkedin className="w-5 h-5" />
            </a>
            <a
              href="https://status.nathanzimmerman.com"
              target="_blank"
              rel="noopener noreferrer"
              className="inline-flex items-center justify-center w-11 h-11 rounded-full text-muted-foreground hover:text-primary hover:bg-accent/60 transition-colors"
              aria-label="Status of the apps"
              title="Status of the apps"
            >
              <Activity className="w-5 h-5" />
            </a>
          </div>
        </div>
      </div>
    </footer>
  );
};

export default Footer;
