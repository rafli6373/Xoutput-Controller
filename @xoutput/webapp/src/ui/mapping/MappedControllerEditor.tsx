import React, { useEffect, useRef, useState } from 'react';
import { Link } from 'react-router-dom';
import { InputDeviceInfo, InputMappingSlotDto, MappedControllerMappingDto } from '@xoutput/api';
import { mappedControllerFeedbackClient, mappedControllersClient, WebSocketSession } from '@xoutput/client';
import { useMappedControllerMappingQuery } from '../../queries/useMappedControllersQuery';
import { useInputsQuery } from '../../queries/useInputsQuery';
import { AsyncState } from '../components/AsyncState';

const SLOT_LABELS: Record<string, string> = {
  LX: 'Left Stick X',
  LY: 'Left Stick Y',
  RX: 'Right Stick X',
  RY: 'Right Stick Y',
  L1: 'Left Bumper (L1)',
  R1: 'Right Bumper (R1)',
  L2: 'Left Trigger (L2)',
  R2: 'Right Trigger (R2)',
  L3: 'Left Stick Click (L3)',
  R3: 'Right Stick Click (R3)',
  Up: 'D-Pad Up',
  Down: 'D-Pad Down',
  Left: 'D-Pad Left',
  Right: 'D-Pad Right',
  Home: 'Guide / Home',
};

const AXIS_SLOTS = new Set(['LX', 'LY', 'RX', 'RY']);
const ORDERED_SLOTS = [
  'LX', 'LY', 'RX', 'RY',
  'L2', 'R2', 'L1', 'R1',
  'Up', 'Down', 'Left', 'Right',
  'A', 'B', 'X', 'Y',
  'Cross', 'Circle', 'Square', 'Triangle',
  'Back', 'Start', 'Share', 'Options',
  'L3', 'R3', 'Home', 'Ps',
];

function toSignedShort(norm: number): number {
  const clamped = Math.max(0, Math.min(1, norm));
  const scaled = (clamped - 0.5) * 2;
  return scaled >= 0 ? Math.round(scaled * 32767) : Math.round(scaled * 32768);
}

const StickRadar = ({ label, x, y }: { label: string; x: number; y: number }) => {
  const leftPct = Math.max(0, Math.min(100, x * 100));
  const topPct = Math.max(0, Math.min(100, (1 - y) * 100));
  return (
    <div className="radar-box">
      <span style={{ fontSize: '0.82rem', fontWeight: 700 }}>{label}</span>
      <div
        className="radar-canvas"
        role="img"
        aria-label={`${label} position X ${x.toFixed(2)}, Y ${y.toFixed(2)}`}
      >
        <div className="radar-axis-h" />
        <div className="radar-axis-v" />
        <div className="radar-deadzone" />
        <div className="radar-dot" style={{ left: `${leftPct}%`, top: `${topPct}%` }} />
      </div>
      <div className="tabular" style={{ fontSize: '0.78rem', color: 'var(--muted)', textAlign: 'center' }}>
        X: <strong style={{ color: 'var(--accent)' }}>{x.toFixed(2)}</strong> ({toSignedShort(x)})
        <br />
        Y: <strong style={{ color: 'var(--accent)' }}>{y.toFixed(2)}</strong> ({toSignedShort(y)})
      </div>
    </div>
  );
};

export const MappedControllerEditor = ({ id }: { id: string }) => {
  const { data: mapping, isLoading, isSuccess, error, refetch } = useMappedControllerMappingQuery(id);
  const { data: inputDevices } = useInputsQuery();

  const [draft, setDraft] = useState<MappedControllerMappingDto | null>(null);
  const [selectedAutoMapDevice, setSelectedAutoMapDevice] = useState('');
  const [liveValues, setLiveValues] = useState<Record<string, number>>({});
  const [saving, setSaving] = useState(false);
  const [toggling, setToggling] = useState(false);
  const [banner, setBanner] = useState<{ kind: 'success' | 'error'; text: string } | null>(null);

  const liveRef = useRef<Record<string, number>>({});

  useEffect(() => {
    if (mapping) {
      setDraft(JSON.parse(JSON.stringify(mapping)));
    }
  }, [mapping]);

  useEffect(() => {
    if (!selectedAutoMapDevice && inputDevices && inputDevices.length > 0) {
      setSelectedAutoMapDevice(inputDevices[0].id);
    }
  }, [inputDevices, selectedAutoMapDevice]);

  useEffect(() => {
    if (!id) return;
    let active = true;
    let session: WebSocketSession | null = null;
    let rafId = 0;

    mappedControllerFeedbackClient
      .connect(id, (feedback) => {
        const next: Record<string, number> = { ...liveRef.current };
        (feedback.sources ?? []).forEach((s) => {
          next[s.id] = s.value;
        });
        liveRef.current = next;
      })
      .then((s) => {
        if (!active) {
          s.close();
          return;
        }
        session = s;
      })
      .catch(() => {
        // Feedback websocket is optional when controller has no active stream
      });

    const tick = () => {
      if (!active) return;
      setLiveValues({ ...liveRef.current });
      rafId = window.requestAnimationFrame(tick);
    };
    rafId = window.requestAnimationFrame(tick);

    return () => {
      active = false;
      window.cancelAnimationFrame(rafId);
      if (session) {
        session.close();
      }
    };
  }, [id]);

  const deviceMap = new Map<string, InputDeviceInfo>();
  (inputDevices ?? []).forEach((d) => deviceMap.set(d.id, d));

  const updateSlot = (slotKey: string, updater: (prev: InputMappingSlotDto) => InputMappingSlotDto) => {
    setDraft((prev) => {
      if (!prev) return prev;
      const existing = prev.inputMapping[slotKey] ?? {
        centerPoint: AXIS_SLOTS.has(slotKey) ? 0.5 : 0,
        mappers: [],
      };
      return {
        ...prev,
        inputMapping: {
          ...prev.inputMapping,
          [slotKey]: updater(existing),
        },
      };
    });
  };

  const setSlotSource = (slotKey: string, deviceId: string, inputId: number | null) => {
    updateSlot(slotKey, (slot) => {
      if (!deviceId || inputId === null) {
        return { ...slot, mappers: [] };
      }
      const prevFirst = slot.mappers[0];
      const inverted = prevFirst ? prevFirst.minValue > prevFirst.maxValue : false;
      return {
        centerPoint: AXIS_SLOTS.has(slotKey) ? 0.5 : 0,
        mappers: [
          {
            device: deviceId,
            inputId,
            minValue: inverted ? 1 : 0,
            maxValue: inverted ? 0 : 1,
          },
        ],
      };
    });
  };

  const toggleSlotInvert = (slotKey: string) => {
    updateSlot(slotKey, (slot) => {
      if (slot.mappers.length === 0) return slot;
      const first = slot.mappers[0];
      const isInverted = first.minValue > first.maxValue;
      return {
        ...slot,
        mappers: [
          {
            ...first,
            minValue: isInverted ? 0 : 1,
            maxValue: isInverted ? 1 : 0,
          },
          ...slot.mappers.slice(1),
        ],
      };
    });
  };

  const handleSave = async () => {
    if (!draft) return;
    setSaving(true);
    setBanner(null);
    try {
      const updated = await mappedControllersClient.updateControllerMapping(draft.id, {
        name: draft.name,
        inputMapping: draft.inputMapping,
        forceFeedbackMapping: draft.forceFeedbackMapping,
      });
      setDraft(updated);
      await refetch();
      setBanner({ kind: 'success', text: 'Mapping saved and bound to live input devices.' });
    } catch (err) {
      setBanner({ kind: 'error', text: err instanceof Error ? err.message : 'Failed to save mapping.' });
    } finally {
      setSaving(false);
    }
  };

  const handleAutoMap = async () => {
    if (!draft || !selectedAutoMapDevice) return;
    setSaving(true);
    setBanner(null);
    try {
      const updated = await mappedControllersClient.autoMapController(draft.id, selectedAutoMapDevice);
      setDraft(updated);
      await refetch();
      setBanner({
        kind: 'success',
        text: 'Auto-Map applied. Move both sticks to verify direction, then save.',
      });
    } catch (err) {
      setBanner({ kind: 'error', text: err instanceof Error ? err.message : 'Auto-Map failed.' });
    } finally {
      setSaving(false);
    }
  };

  const handleToggleActive = async () => {
    if (!draft) return;
    setToggling(true);
    setBanner(null);
    try {
      if (draft.active) {
        await mappedControllersClient.stopController(draft.id);
      } else {
        await mappedControllersClient.startController(draft.id);
      }
      await refetch();
    } catch (err) {
      setBanner({ kind: 'error', text: err instanceof Error ? err.message : 'Failed to toggle emulation.' });
    } finally {
      setToggling(false);
    }
  };

  const sortedSlotKeys = draft
    ? Object.keys(draft.inputMapping).sort((a, b) => {
        const ia = ORDERED_SLOTS.indexOf(a);
        const ib = ORDERED_SLOTS.indexOf(b);
        return (ia === -1 ? 999 : ia) - (ib === -1 ? 999 : ib);
      })
    : [];

  return (
    <>
      <div className="page-header">
        <div>
          <p className="page-kicker">01 / CONTROLLER CALIBRATION &amp; MAPPING</p>
          <h1 id="main-content" tabIndex={-1} className="page-title">
            {draft ? draft.name : 'Controller Mapping'}
          </h1>
          <p className="page-desc">
            Assign physical sticks, triggers, and buttons to this virtual controller.
          </p>
        </div>
        <div style={{ display: 'flex', flexWrap: 'wrap', gap: '8px' }}>
          <Link to="/" className="btn">
            Back to List
          </Link>
          {draft ? (
            <button
              type="button"
              className={`btn ${draft.active ? '' : 'btn-primary'}`}
              disabled={toggling}
              onClick={handleToggleActive}
            >
              {toggling ? 'Working...' : draft.active ? 'Stop Emulation' : 'Start Emulation'}
            </button>
          ) : null}
          <button type="button" className="btn btn-primary" disabled={saving || !draft} onClick={handleSave}>
            {saving ? 'Saving...' : 'Save Mapping'}
          </button>
        </div>
      </div>

      {banner ? (
        <div
          className={`banner ${banner.kind === 'error' ? 'banner-error' : 'banner-success'}`}
          role={banner.kind === 'error' ? 'alert' : 'status'}
          aria-live={banner.kind === 'error' ? 'assertive' : 'polite'}
        >
          <span>{banner.text}</span>
          <button type="button" className="btn btn-sm" onClick={() => setBanner(null)}>
            Dismiss
          </button>
        </div>
      ) : null}

      <AsyncState
        isLoading={isLoading}
        isSuccess={isSuccess && Boolean(draft)}
        error={error}
        loadingLabel="Loading controller mapping..."
        onRetry={() => refetch()}
      >
        {() => {
          const current = draft!;
          const lx = liveValues.LX ?? 0.5;
          const ly = liveValues.LY ?? 0.5;
          const rx = liveValues.RX ?? 0.5;
          const ry = liveValues.RY ?? 0.5;
          const l2 = liveValues.L2 ?? 0;
          const r2 = liveValues.R2 ?? 0;

          return (
            <div style={{ display: 'flex', flexDirection: 'column', gap: '18px' }}>
              <div className="grid-editor-top">
                <section className="panel" style={{ display: 'flex', flexDirection: 'column', gap: '16px' }}>
                  <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: '8px' }}>
                    <h2 className="section-title">Live Stick Telemetry</h2>
                    <span className="status-chip">
                      <span className={`status-dot ${current.active ? 'active' : 'idle'}`} aria-hidden="true" />
                      {current.active ? 'Active' : 'Stopped'}
                    </span>
                  </div>

                  <div className="radar-grid">
                    <StickRadar label="Left Stick" x={lx} y={ly} />
                    <StickRadar label="Right Stick" x={rx} y={ry} />
                  </div>

                  <div className="grid-two" style={{ paddingTop: '10px', borderTop: '1px solid var(--border-subtle)' }}>
                    <div style={{ fontSize: '0.82rem' }}>
                      <div style={{ display: 'flex', justifyContent: 'space-between', marginBottom: '4px' }}>
                        <span>Left Trigger (L2)</span>
                        <span className="tabular">{Math.round(l2 * 100)}%</span>
                      </div>
                      <div className="meter-track">
                        <div className="meter-fill" style={{ width: `${Math.round(Math.max(0, Math.min(1, l2)) * 100)}%` }} />
                      </div>
                    </div>
                    <div style={{ fontSize: '0.82rem' }}>
                      <div style={{ display: 'flex', justifyContent: 'space-between', marginBottom: '4px' }}>
                        <span>Right Trigger (R2)</span>
                        <span className="tabular">{Math.round(r2 * 100)}%</span>
                      </div>
                      <div className="meter-track">
                        <div className="meter-fill" style={{ width: `${Math.round(Math.max(0, Math.min(1, r2)) * 100)}%` }} />
                      </div>
                    </div>
                  </div>
                </section>

                <section className="panel" style={{ display: 'flex', flexDirection: 'column', gap: '12px', justifyContent: 'space-between' }}>
                  <div style={{ display: 'flex', flexDirection: 'column', gap: '12px' }}>
                    <h2 className="section-title">Quick Auto-Map</h2>
                    <p style={{ margin: 0, fontSize: '0.84rem', color: 'var(--muted)' }}>
                      Assign sticks, triggers, and buttons from the selected controller.
                    </p>
                    <div className="field">
                      <label htmlFor="automap-device-select">Source Input Hardware</label>
                      <select
                        id="automap-device-select"
                        className="select"
                        value={selectedAutoMapDevice}
                        onChange={(e) => setSelectedAutoMapDevice(e.target.value)}
                      >
                        {(inputDevices ?? []).length === 0 ? (
                          <option value="">No input devices connected</option>
                        ) : (
                          (inputDevices ?? []).map((dev) => (
                            <option key={dev.id} value={dev.id}>
                              {dev.name} ({dev.deviceApi})
                            </option>
                          ))
                        )}
                      </select>
                    </div>
                  </div>
                  <button
                    type="button"
                    className="btn btn-primary"
                    disabled={saving || !selectedAutoMapDevice}
                    onClick={handleAutoMap}
                  >
                    Apply Auto-Map
                  </button>
                </section>
              </div>

              {/* Full-width input mapping matrix */}
              <div
                tabIndex={0}
                role="region"
                aria-labelledby="mapping-matrix-caption"
                className="table-wrapper"
              >
                <table className="mapping-table">
                  <caption id="mapping-matrix-caption">
                    Input Mapping Matrix ({current.deviceType})
                  </caption>
                  <thead>
                    <tr>
                      <th scope="col">Target</th>
                      <th scope="col">Input Device</th>
                      <th scope="col">Hardware Source</th>
                      <th scope="col">Direction</th>
                      <th scope="col">Live</th>
                    </tr>
                  </thead>
                  <tbody>
                    {sortedSlotKeys.map((slotKey) => {
                      const slot = current.inputMapping[slotKey];
                      const firstMapper = slot?.mappers?.[0];
                      const selectedDevId = firstMapper?.device ?? '';
                      const selectedDevice = deviceMap.get(selectedDevId);
                      const isInverted = Boolean(firstMapper && firstMapper.minValue > firstMapper.maxValue);
                      const liveVal = liveValues[slotKey] ?? (AXIS_SLOTS.has(slotKey) ? 0.5 : 0);

                      return (
                        <tr key={slotKey}>
                          <th scope="row">{SLOT_LABELS[slotKey] ?? slotKey}</th>
                          <td data-label="Input Device">
                            <select
                              aria-label={`${slotKey} input device`}
                              className="select select-compact"
                              value={selectedDevId}
                              onChange={(e) => {
                                const nextDev = e.target.value;
                                const devObj = deviceMap.get(nextDev);
                                const firstSourceId = devObj?.sources?.[0]?.id ?? null;
                                setSlotSource(slotKey, nextDev, nextDev ? firstSourceId : null);
                              }}
                            >
                              <option value="">Unmapped</option>
                              {(inputDevices ?? []).map((dev) => (
                                <option key={dev.id} value={dev.id}>
                                  {dev.name} ({dev.deviceApi})
                                </option>
                              ))}
                              {selectedDevId && !selectedDevice ? (
                                <option value={selectedDevId}>{selectedDevId} (Offline)</option>
                              ) : null}
                            </select>
                          </td>
                          <td data-label="Hardware Source">
                            <select
                              aria-label={`${slotKey} hardware source`}
                              className="select select-compact"
                              disabled={!selectedDevId}
                              value={firstMapper ? String(firstMapper.inputId) : ''}
                              onChange={(e) => {
                                const parsed = Number(e.target.value);
                                setSlotSource(slotKey, selectedDevId, Number.isNaN(parsed) ? null : parsed);
                              }}
                            >
                              {!selectedDevId ? <option value="">Select device first</option> : null}
                              {(selectedDevice?.sources ?? []).map((src) => (
                                <option key={src.id} value={String(src.id)}>
                                  {src.name} ({src.type})
                                </option>
                              ))}
                              {firstMapper && selectedDevice && !selectedDevice.sources.some((s) => s.id === firstMapper.inputId) ? (
                                <option value={String(firstMapper.inputId)}>Source #{firstMapper.inputId}</option>
                              ) : null}
                            </select>
                          </td>
                          <td data-label="Direction">
                            {firstMapper ? (
                              <button
                                type="button"
                                className={`btn btn-sm ${isInverted ? 'btn-primary' : ''}`}
                                aria-pressed={isInverted}
                                onClick={() => toggleSlotInvert(slotKey)}
                              >
                                {isInverted ? 'Inverted' : 'Normal'}
                              </button>
                            ) : (
                              <span style={{ color: 'var(--muted)' }}>Not set</span>
                            )}
                          </td>
                          <td data-label="Live" className="tabular" style={{ fontWeight: 700, color: AXIS_SLOTS.has(slotKey) ? 'var(--accent)' : 'var(--text)' }}>
                            {liveVal.toFixed(2)}
                          </td>
                        </tr>
                      );
                    })}
                  </tbody>
                </table>
              </div>
            </div>
          );
        }}
      </AsyncState>
    </>
  );
};
