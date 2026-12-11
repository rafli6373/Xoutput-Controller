import React, { ReactElement } from 'react';

export type AsyncStateProps = {
  isLoading: boolean;
  isSuccess: boolean;
  error: unknown;
  loadingLabel: string;
  onRetry?: () => void;
  children: () => ReactElement;
};

export const AsyncState = ({ isLoading, isSuccess, error, loadingLabel, onRetry, children }: AsyncStateProps) => {
  if (isLoading) {
    return (
      <div className="state-box" role="status" aria-live="polite">
        <h2>{loadingLabel}</h2>
        <p>Fetching live state from XOutput server.</p>
        <progress aria-label={loadingLabel} style={{ width: '220px', accentColor: 'var(--accent)' }} />
      </div>
    );
  }

  if (isSuccess) {
    return children();
  }

  const message = error instanceof Error ? error.message : String(error ?? 'Unable to contact XOutput server.');
  return (
    <div className="state-box" role="alert">
      <h2>Could not load data</h2>
      <p>{message}</p>
      {onRetry ? (
        <button type="button" className="btn btn-primary" onClick={onRetry}>
          Try Again
        </button>
      ) : null}
    </div>
  );
};
