import type { UrlListItem } from '../types/api';

interface UrlTableProps {
  urls: UrlListItem[];
  onDelete: (alias: string) => void;
}

export function UrlTable({ urls, onDelete }: UrlTableProps) {
  if (urls.length === 0) {
    return <p>No shortened URLs yet.</p>;
  }

  return (
    <table className="url-table">
      <thead>
        <tr>
          <th>Short URL</th>
          <th>Original URL</th>
          <th></th>
        </tr>
      </thead>
      <tbody>
        {urls.map((url) => (
          <tr key={url.alias}>
            <td>
              <a href={url.shortUrl} target="_blank" rel="noopener noreferrer">
                {url.shortUrl}
              </a>
            </td>
            <td>{url.fullUrl}</td>
            <td>
              <button className="btn-ghost" aria-label={`Delete ${url.alias}`} onClick={() => onDelete(url.alias)}>
                ❌
              </button>
            </td>
          </tr>
        ))}
      </tbody>
    </table>
  );
}
