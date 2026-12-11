import React, { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import QRCode from 'qrcode';
import { useEmulatorsQuery } from '../../queries/useSystemQueries';
import { AsyncState } from '../components/AsyncState';

export const WebControllerLauncher = () => {
  const { data: emulators, isLoading, isSuccess, error, refetch } = useEmulatorsQuery();
  const [qrUrl, setQrUrl] = useState<string>('');

  const pageUrl = typeof window !== 'undefined' ? window.location.href : '';

  useEffect(() => {
    if (!pageUrl) return;
    QRCode.toDataURL(pageUrl, { width: 180, margin: 1 })
      .then(setQrUrl)
      .catch(() => setQrUrl(''));
  }, [pageUrl]);

  return (
    <>
      <div className="page-header">
        <div>
          <p className="page-kicker">04 / TOUCH &amp; REMOTE GAMEPAD</p>
          <h1 id="main-content" tabIndex={-1} className="page-title">
            Web Gamepad Launcher
          </h1>
          <p className="page-desc">
            Turn this browser or a mobile phone on the same Wi-Fi network into a virtual Xbox 360 or DualShock 4 controller.
          </p>
        </div>
      </div>

      <AsyncState
        isLoading={isLoading}
        isSuccess={isSuccess}
        error={error}
        loadingLabel="Checking installed virtual gamepad drivers..."
        onRetry={() => refetch()}
      >
        {() => {
          const entries = Object.entries(emulators ?? {});
          const installed = entries.filter(([, details]) => details.installed);

          if (installed.length === 0) {
            return (
              <div className="state-box">
                <h2>No emulation driver available</h2>
                <p>
                  Install ViGEmBus on the host PC and restart XOutput.Server to launch a virtual Web Gamepad.
                </p>
              </div>
            );
          }

          return (
            <div className="grid-telemetry">
              <div style={{ display: 'flex', flexDirection: 'column', gap: '16px' }}>
                {installed.map(([emulatorName, details]) => (
                  <section key={emulatorName} className="panel" style={{ display: 'flex', flexDirection: 'column', gap: '12px' }}>
                    <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
                      <h2 className="section-title">{emulatorName}</h2>
                      <span className="status-chip">
                        <span className="status-dot active" aria-hidden="true" />
                        Installed
                      </span>
                    </div>
                    <div style={{ display: 'flex', flexWrap: 'wrap', gap: '10px' }}>
                      {details.supportedDeviceTypes.map((deviceType) => (
                        <Link
                          key={deviceType}
                          to={`/play/${encodeURIComponent(deviceType)}/${encodeURIComponent(emulatorName)}`}
                          className="btn btn-primary"
                        >
                          Launch {deviceType === 'SonyDualShock4' ? 'DualShock 4' : 'Xbox 360'}
                        </Link>
                      ))}
                    </div>
                  </section>
                ))}
              </div>

              <section className="panel" style={{ display: 'flex', flexDirection: 'column', gap: '12px', alignItems: 'flex-start' }}>
                <h2 className="section-title">Open on Phone (LAN)</h2>
                <p style={{ margin: 0, fontSize: '0.86rem', color: 'var(--muted)' }}>
                  Scan this QR code from a phone connected to the same network, or open the server LAN IP on port 8000.
                </p>
                {qrUrl ? (
                  <img
                    src={qrUrl}
                    width={180}
                    height={180}
                    alt="QR code to open XOutput Web Gamepad on a mobile device"
                    style={{ border: '1.5px solid var(--border)', borderRadius: '4px', background: '#FFFFFF' }}
                  />
                ) : null}
                <code style={{ fontSize: '0.8rem', color: 'var(--muted)', wordBreak: 'break-all' }}>{pageUrl}</code>
              </section>
            </div>
          );
        }}
      </AsyncState>
    </>
  );
};
