import { useState, type FormEvent } from 'react';

interface ShortenFormProps {
  onSubmit: (fullUrl: string, customAlias?: string) => Promise<boolean>;
  disabled?: boolean;
}

export function ShortenForm({ onSubmit, disabled }: ShortenFormProps) {
  const [fullUrl, setFullUrl] = useState('');
  const [customAlias, setCustomAlias] = useState('');
  const [validationError, setValidationError] = useState<string | null>(null);
  const [submitting, setSubmitting] = useState(false);


  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    setValidationError(null);

    const trimmedUrl = fullUrl.trim();

    if (!trimmedUrl) {
      setValidationError('URL is required.');
      return;
    }

    if (!isValidUrl(trimmedUrl)) {
      setValidationError('Please enter a valid URL.');
      return;
    }

    const trimmedAlias = customAlias.trim();

    if (trimmedAlias && !/^[a-zA-Z0-9-]+$/.test(trimmedAlias)) {
      setValidationError('Alias may only contain letters, numbers, and hyphens.');
      return;
    }

    if (trimmedAlias && (trimmedAlias.length < 2 || trimmedAlias.length > 64)) {
      setValidationError('Alias must be between 2 and 64 characters long.');
      return;
    }

    setSubmitting(true);

    try {
      const succeeded = await onSubmit(fullUrl.trim(), customAlias.trim() || undefined);
      if (succeeded) {
        setFullUrl('');
        setCustomAlias('');
      }
    } finally {
      setSubmitting(false);
    }
  };

  function isValidUrl(value: string): boolean {
    try {
      new URL(value);
      return true;
    } catch {
      return false;
    }
  }

  return (
    <form className="shorten-form" onSubmit={handleSubmit} noValidate>
      <div className="field">
        <label htmlFor="fullUrl">Long URL</label>
        <input
          id="fullUrl"
          type="url"
          placeholder="https://example.com/very/long/path"
          value={fullUrl}
          onChange={(e) => setFullUrl(e.target.value)}
          disabled={disabled || submitting}
          aria-required="true"
          aria-describedby={validationError ? 'form-error' : undefined}
        />
      </div>

      <div className="field">
        <label htmlFor="customAlias">
          Custom alias <span className="optional">(optional)</span>
        </label>
        <input
          id="customAlias"
          type="text"
          placeholder="my-custom-alias"
          value={customAlias}
          onChange={(e) => setCustomAlias(e.target.value)}
          disabled={disabled || submitting}
        />
      </div>

      {validationError && (
        <p id="form-error" className="error" role="alert">
          {validationError}
        </p>
      )}

      <button type="submit" className="btn-primary" disabled={disabled || submitting}>
        {submitting ? 'Shortening…' : 'Shorten URL'}
      </button>
    </form>
  );
}
