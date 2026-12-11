import React from 'react';
import { Link } from 'react-router-dom';
import { useInputsQuery } from '../../queries/useInputsQuery';
import { AsyncState } from '../components/AsyncState';

export const InputDevices = () => {
  const { data: inputs, isLoading, isSuccess, error, refetch } = useInputsQuery();

  return (
    <>
      <div className="page-header">
        <div>
          <p className="page-kicker">03 / INPUT HARDWARE</p>
          <h1 id="main-content" tabIndex={-1} className="page-title">
            Input Hardware
          </h1>
          <p className="page-desc">
            Physical controllers and input devices streaming live telemetry into XOutput.Server from XOutput.App or the Browser Gamepad Reader.
          </p>
        </div>
        <button type="button" className="btn" onClick={() => refetch()}>
          Refresh Devices
        </button>
      </div>

      <AsyncState
        isLoading={isLoading}
        isSuccess={isSuccess}
        error={error}
        loadingLabel="Loading connected input hardware..."
        onRetry={() => refetch()}
      >
        {() => {
          const list = inputs ?? [];
          if (list.length === 0) {
            return (
              <div className="state-box">
                <h2>No input hardware connected</h2>
                <p>
                  Start the XOutput desktop app (XOutput.App) and connect it to this server, or stream a controller from the Browser Gamepad page.
                </p>
                <div style={{ display: 'flex', flexWrap: 'wrap', gap: '10px' }}>
                  <Link to="/inputreader" className="btn btn-primary">
                    Open Browser Gamepad
                  </Link>
                  <button type="button" className="btn" onClick={() => refetch()}>
                    Check Again
                  </button>
                </div>
              </div>
            );
          }

          return (
            <div className="grid-cards">
              {list.map((device) => {
                const axisCount = device.sources.filter((s) => s.type.startsWith('Axis')).length;
                const buttonCount = device.sources.filter((s) => s.type === 'Button').length;
                const sliderCount = device.sources.filter((s) => s.type === 'Slider').length;
                const dpadCount = device.sources.filter((s) => s.type === 'Dpad').length;
                const motorCount = device.targets?.length ?? 0;

                return (
                  <article key={device.id} className="panel" style={{ display: 'flex', flexDirection: 'column', gap: '12px' }}>
                    <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start', gap: '8px' }}>
                      <div>
                        <h2 className="section-title">{device.name}</h2>
                        <div style={{ fontSize: '0.78rem', color: 'var(--muted)', marginTop: '2px', wordBreak: 'break-all' }}>
                          {device.id}
                        </div>
                      </div>
                      <span className="status-chip">
                        <span className="status-dot active" aria-hidden="true" />
                        {device.deviceApi}
                      </span>
                    </div>

                    <div className="panel-inset tabular" style={{ display: 'flex', flexWrap: 'wrap', gap: '12px', fontSize: '0.82rem' }}>
                      <span>{axisCount} Axes</span>
                      <span>{buttonCount} Buttons</span>
                      <span>{sliderCount} Sliders</span>
                      <span>{dpadCount} D-Pads</span>
                      <span>{motorCount} FFB Motors</span>
                    </div>

                    <Link to={`/inputs/${encodeURIComponent(device.id)}`} className="btn btn-sm btn-primary">
                      Inspect Live Telemetry
                    </Link>
                  </article>
                );
              })}
            </div>
          );
        }}
      </AsyncState>
    </>
  );
};
