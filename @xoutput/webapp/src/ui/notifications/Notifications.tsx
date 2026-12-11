import React, { useState } from 'react';
import { useQueryClient } from 'react-query';
import { notificationClient } from '@xoutput/client';
import Translation from '../../translation/Translation';
import { useNotificationsQuery } from '../../queries/useNotificationsQuery';
import { AsyncState } from '../components/AsyncState';

function formatTimestamp(createdAt: string): string {
  const date = new Date(createdAt);
  if (Number.isNaN(date.getTime())) {
    return createdAt;
  }
  return new Intl.DateTimeFormat(undefined, {
    dateStyle: 'medium',
    timeStyle: 'short',
  }).format(date);
}

function getLevelDotClass(level: string): string {
  switch (level) {
    case 'Error':
      return 'error';
    case 'Warning':
      return 'warn';
    default:
      return 'idle';
  }
}

export const Notifications = () => {
  const queryClient = useQueryClient();
  const { data: notifications, isLoading, isSuccess, error, refetch } = useNotificationsQuery();
  const [busyId, setBusyId] = useState<string | null>(null);
  const [banner, setBanner] = useState<{ kind: 'success' | 'error'; text: string } | null>(null);

  const acknowledge = async (id: string) => {
    setBusyId(id);
    setBanner(null);
    try {
      await notificationClient.acknowledge(id);
      await queryClient.invalidateQueries('get-notifications');
      await refetch();
      setBanner({ kind: 'success', text: 'Notification acknowledged.' });
    } catch (err) {
      setBanner({ kind: 'error', text: err instanceof Error ? err.message : 'Failed to acknowledge notification.' });
    } finally {
      setBusyId(null);
    }
  };

  return (
    <>
      <div className="page-header">
        <div>
          <p className="page-kicker">06 / SYSTEM LOG &amp; ALERTS</p>
          <h1 id="main-content" tabIndex={-1} className="page-title">
            Notifications
          </h1>
          <p className="page-desc">
            Driver warnings, emulation errors, and server status notices reported by XOutput.Server.
          </p>
        </div>
        <button type="button" className="btn" onClick={() => refetch()}>
          Refresh
        </button>
      </div>

      {banner ? (
        <div
          className={`banner ${banner.kind === 'error' ? 'banner-error' : 'banner-success'}`}
          role={banner.kind === 'error' ? 'alert' : 'status'}
        >
          <span>{banner.text}</span>
          <button type="button" className="btn btn-sm" onClick={() => setBanner(null)}>
            Dismiss
          </button>
        </div>
      ) : null}

      <AsyncState
        isLoading={isLoading}
        isSuccess={isSuccess}
        error={error}
        loadingLabel="Loading server notifications..."
        onRetry={() => refetch()}
      >
        {() => {
          const list = notifications ?? [];
          if (list.length === 0) {
            return (
              <div className="state-box">
                <h2>No notifications</h2>
                <p>XOutput.Server has not reported any warnings or errors during this session.</p>
              </div>
            );
          }

          return (
            <div style={{ display: 'flex', flexDirection: 'column', gap: '12px' }}>
              {list.map((n) => (
                <article
                  key={n.id}
                  className="panel"
                  style={{ display: 'flex', flexWrap: 'wrap', alignItems: 'center', justifyContent: 'space-between', gap: '12px' }}
                >
                  <div style={{ display: 'flex', flexDirection: 'column', gap: '6px', minWidth: 0, flex: '1 1 260px' }}>
                    <div style={{ display: 'flex', flexWrap: 'wrap', alignItems: 'center', gap: '8px' }}>
                      <span className="status-chip">
                        <span className={`status-dot ${getLevelDotClass(n.level)}`} aria-hidden="true" />
                        {n.level || 'Information'}
                      </span>
                      <span style={{ fontSize: '0.8rem', color: 'var(--muted)' }}>{formatTimestamp(n.createdAt)}</span>
                      {n.acknowledged ? (
                        <span style={{ fontSize: '0.78rem', color: 'var(--muted)' }}>(Acknowledged)</span>
                      ) : null}
                    </div>
                    <div style={{ fontWeight: 600 }}>{Translation.translate(n.key, n.parameters)}</div>
                  </div>

                  {!n.acknowledged ? (
                    <button
                      type="button"
                      className="btn btn-sm btn-primary"
                      disabled={busyId === n.id}
                      onClick={() => acknowledge(n.id)}
                    >
                      {busyId === n.id ? 'Saving...' : Translation.translate('Acknowledge')}
                    </button>
                  ) : null}
                </article>
              ))}
            </div>
          );
        }}
      </AsyncState>
    </>
  );
};
