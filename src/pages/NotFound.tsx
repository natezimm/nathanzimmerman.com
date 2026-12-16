import { useLocation } from 'react-router-dom';
import { useEffect } from 'react';

const NotFound = () => {
  const location = useLocation();

  // Moving here inside the app keeps the last page's head; mark this one as not a page to index.
  useEffect(() => {
    const previousTitle = document.title;
    document.title = 'Page not found · Nathan Zimmerman';
    const canonical = document.head.querySelector('link[rel="canonical"]');
    canonical?.remove();
    const robots = document.createElement('meta');
    robots.name = 'robots';
    robots.content = 'noindex';
    document.head.appendChild(robots);
    return () => {
      robots.remove();
      if (canonical) document.head.appendChild(canonical);
      document.title = previousTitle;
    };
  }, []);

  useEffect(() => {
    console.error(
      '404 Error: User attempted to access non-existent route:',
      location.pathname
    );
  }, [location.pathname]);

  return (
    <div className="flex min-h-screen items-center justify-center bg-background text-foreground">
      <div className="text-center">
        <h1 className="mb-4 text-4xl font-bold">404</h1>
        <p className="mb-4 text-xl text-muted-foreground">
          Oops! Page not found
        </p>
        <a
          href="/"
          className="text-primary underline underline-offset-4 hover:text-primary/80"
        >
          Return to Home
        </a>
      </div>
    </div>
  );
};

export default NotFound;
