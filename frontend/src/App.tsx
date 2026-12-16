import { useUrlShortener } from './hooks/useUrlShortener';
import { ShortenForm } from './components/ShortenForm';
import { ResultBanner } from './components/ResultBanner';
import { UrlTable } from './components/UrlTable';

export default function App() {
  const { urlListResponse, loading, error, lastCreated, shorten, deleteUrl, clearLastCreated, onPageChange } = useUrlShortener();
  const totalPages = urlListResponse ? Math.ceil(urlListResponse.totalCount / urlListResponse.pageSize) : 0;

  return (
    <div className="app">
      <header className="app-header">
        <div className="app-header__inner">
          <div className="logo">
            <span className="logo__mark" aria-hidden="true">⌁</span>
            <span className="logo__name">Snip</span>
          </div>
          <p className="tagline">Long URLs, made short.</p>
        </div>
      </header>

      <main className="app-main">
        <section className="card shorten-card" aria-labelledby="shorten-heading">
          <h2 id="shorten-heading" className="card__title">
            Shorten a URL
          </h2>
          <ShortenForm onSubmit={shorten} />
        </section>

        {lastCreated && (
          <ResultBanner result={lastCreated} onDismiss={clearLastCreated} />
        )}

        {error && (
          <div className="banner banner--error" role="alert">
            <strong>Error:</strong> {error}
          </div>
        )}

        <section className="card" aria-labelledby="list-heading">
          <h2 id="list-heading" className="card__title">
            All shortened URLs
            {urlListResponse && urlListResponse.totalCount > 0 && (
              <span className="badge">{urlListResponse.totalCount}</span>
            )}
          </h2>
          {loading ? (
            <p className="loading">Loading…</p>
          ) : (
            <UrlTable urls={urlListResponse?.items ?? []} onDelete={deleteUrl} />
          )}

          {/* Pagination Controls */}
          {urlListResponse && urlListResponse.totalCount > 0 && (
            <div className="pagination">
              <button aria-label="Previous page" onClick={() => onPageChange(urlListResponse.page - 1)} disabled={urlListResponse.page === 1 || loading}>
                &lt;
              </button>
              <span>
                {urlListResponse.page} of {totalPages}
              </span>
              <button aria-label="Next page" onClick={() => onPageChange(urlListResponse.page + 1)} disabled={urlListResponse.page >= totalPages || loading}>
                &gt;
              </button>
            </div>
          )}
        </section>
      </main>

      <footer className="app-footer">
        <p>Snip URL Shortener</p>
      </footer>
    </div>
  );
}
