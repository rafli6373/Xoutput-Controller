import React, { useState } from 'react';
import { Link } from 'react-router-dom';
import { emulatedControllersClient } from '@xoutput/client';
import { useEmulatedControllersQuery } from '../../queries/useEmulatedControllersQuery';
import { AsyncState } from '../components/AsyncState';

export const EmulatedControllers = () => {
  const { data: controllers, isLoading, isSuccess, error, refetch } = useEmulatedControllersQuery();
  const [busyId, setBusyId] = useState<string | null>(null);
  const [banner, setBanner] = useState<{ kind: 'success' | 'error'; text: string } | null>(null);

  const disconnect = async (id: string, name: string) => {
    setBusyId(id);
    setBanner(null);
    try {
      await emulatedControllersClient.deleteController(id);
      setBanner({ kind: 'success', text: `Disconnected virtual controller "${name}".` });
      await refetch();
    } catch (err) {
      setBanner({ kind: 'error', text: err instanceof Error ? err.message : 'Failed to disconnect controller.' });
    } finally {
      setBusyId(null);
    }
  };

  return (
    <>
      <div className="page-header">
        <div>
          <p className="page-kicker">02 / ACTIVE VIRTUAL CONTROLLERS</p>
          <h1 id="main-content" tabIndex={-1} className="page-title">
            Active Virtual Controllers
          </h1>
          <p className="page-desc">
            Inspect virtual controllers currently plugged into Windows via Web Gamepad sessions and disconnect stuck slots.
          </p>
        </div>
        <Link to="/web-controller" className="btn btn-primary">
          Open Web Gamepad
        </Link>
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
        loadingLabel="Loading active virtual controllers..."
        onRetry={() => refetch()}
      >
        {() => {
          const list = controllers ?? [];
          if (list.length === 0) {
            return (
              <div className="state-box">
                <h2>No active web-emulated controllers</h2>
                <p>
                  Launch a virtual controller from the Web Gamepad page (on this PC or a phone on your LAN) to see it here.
                </p>
                <Link to="/web-controller" className="btn btn-primary">
                  Launch Web Gamepad
                </Link>
              </div>
            );
          }

          return (
            <div className="grid-cards">
              {list.map((c) => (
                <article key={c.id} className="panel" style={{ display: 'flex', flexDirection: 'column', gap: '12px' }}>
                  <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: '8px' }}>
                    <h2 className="section-title">{c.name || c.id}</h2>
                    <span className="status-chip">
                      <span className="status-dot active" aria-hidden="true" />
                      Connected
                    </span>
                  </div>
                  <div style={{ fontSize: '0.84rem', color: 'var(--muted)', display: 'flex', flexDirection: 'column', gap: '4px' }}>
                    <span>Type: {c.deviceType}</span>
                    <span>Driver: {c.emulator}</span>
                    <span>Client IP: {c.address}</span>
                  </div>
                  <button
                    type="button"
                    className="btn btn-sm btn-danger"
                    disabled={busyId === c.id}
                    onClick={() => disconnect(c.id, c.name || c.id)}
                  >
                    {busyId === c.id ? 'Disconnecting...' : 'Disconnect'}
                  </button>
                </article>
              ))}
            </div>
          );
        }}
      </AsyncState>
    </>
  );
};
