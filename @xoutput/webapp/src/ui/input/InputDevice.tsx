import React, { useEffect, useRef, useState } from 'react';
import { Link } from 'react-router-dom';
import { InputDeviceSource } from '@xoutput/api';
import { inputDeviceFeedbackClient, WebSocketSession } from '@xoutput/client';
import { useInputQuery } from '../../queries/useInputsQuery';
import { AsyncState } from '../components/AsyncState';

export type InputDeviceProps = {
  id: string;
};

function renderSourceGroup(title: string, sources: InputDeviceSource[], values: Record<number, number>) {
  if (sources.length === 0) return null;
  return (
    <section className="panel" style={{ display: 'flex', flexDirection: 'column', gap: '12px' }}>
      <h2 className="section-title">{title}</h2>
      <div className="telemetry-wrap">
        {sources.map((s) => {
          const raw = values[s.id] ?? (s.type.startsWith('Axis') ? 0.5 : 0);
          const pct = Math.max(0, Math.min(100, Math.round(raw * 100)));
          return (
            <div key={s.id} className="telemetry-cell">
              <div style={{ display: 'flex', justifyContent: 'space-between', gap: '6px', fontSize: '0.78rem' }}>
                <span style={{ fontWeight: 700 }}>{s.name}</span>
                <span className="tabular" style={{ color: 'var(--muted)' }}>
                  {raw.toFixed(2)}
                </span>
              </div>
              <div className="meter-track" aria-hidden="true">
                <div className="meter-fill" style={{ width: `${pct}%` }} />
              </div>
              <div style={{ fontSize: '0.72rem', color: 'var(--muted)' }}>{s.type}</div>
            </div>
          );
        })}
      </div>
    </section>
  );
}

export const InputDevice = ({ id }: InputDeviceProps) => {
  const { data: input, isLoading, isSuccess, error, refetch } = useInputQuery(id);
  const valuesRef = useRef<Record<number, number>>({});
  const dirtyRef = useRef(false);
  const [liveValues, setLiveValues] = useState<Record<number, number>>({});
  const [wsState, setWsState] = useState<'connecting' | 'connected' | 'error'>('connecting');

  useEffect(() => {
    let cancelled = false;
    let session: WebSocketSession | undefined;
    valuesRef.current = {};
    setLiveValues({});
    setWsState('connecting');

    inputDeviceFeedbackClient
      .connect(id, (feedback) => {
        feedback.sources.forEach((s) => {
          valuesRef.current[s.id] = s.value;
        });
        dirtyRef.current = true;
      })
      .then((s) => {
        if (cancelled) {
          s.close();
          return;
        }
        session = s;
        setWsState('connected');
      })
      .catch(() => {
        if (!cancelled) {
          setWsState('error');
        }
      });

    let rafId = 0;
    const tick = () => {
      if (dirtyRef.current) {
        dirtyRef.current = false;
        setLiveValues({ ...valuesRef.current });
      }
      rafId = window.requestAnimationFrame(tick);
    };
    rafId = window.requestAnimationFrame(tick);

    return () => {
      cancelled = true;
      window.cancelAnimationFrame(rafId);
      if (session) {
        session.close();
      }
    };
  }, [id]);

  return (
    <>
      <div className="page-header">
        <div>
          <p className="page-kicker">03 / INPUT TELEMETRY INSPECTOR</p>
          <h1 id="main-content" tabIndex={-1} className="page-title">
            {input ? input.name : 'Input Hardware Inspector'}
          </h1>
          <p className="page-desc" style={{ wordBreak: 'break-all' }}>
            {input ? `${input.deviceApi} | ID: ${input.id}` : `Device ID: ${id}`}
          </p>
        </div>
        <div style={{ display: 'flex', flexWrap: 'wrap', gap: '10px', alignItems: 'center' }}>
          <span className="status-chip">
            <span
              className={`status-dot ${wsState === 'connected' ? 'active' : wsState === 'error' ? 'error' : 'warn'}`}
              aria-hidden="true"
            />
            {wsState === 'connected' ? 'Live Telemetry' : wsState === 'error' ? 'Stream Offline' : 'Connecting...'}
          </span>
          <Link to="/inputs" className="btn">
            Back to Hardware
          </Link>
        </div>
      </div>

      <AsyncState
        isLoading={isLoading}
        isSuccess={isSuccess}
        error={error}
        loadingLabel="Loading input device details..."
        onRetry={() => refetch()}
      >
        {() => {
          if (!input) return null;
          const axes = input.sources.filter((s) => s.type.startsWith('Axis'));
          const buttons = input.sources.filter((s) => s.type === 'Button');
          const sliders = input.sources.filter((s) => s.type === 'Slider');
          const dpads = input.sources.filter((s) => s.type === 'Dpad');

          return (
            <div style={{ display: 'flex', flexDirection: 'column', gap: '16px' }}>
              {renderSourceGroup(`Axes (${axes.length})`, axes, liveValues)}
              {renderSourceGroup(`Buttons (${buttons.length})`, buttons, liveValues)}
              {renderSourceGroup(`Sliders (${sliders.length})`, sliders, liveValues)}
              {renderSourceGroup(`D-Pads (${dpads.length})`, dpads, liveValues)}
            </div>
          );
        }}
      </AsyncState>
    </>
  );
};
