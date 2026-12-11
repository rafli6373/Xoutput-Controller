import React, { useCallback, useState } from 'react';
import { GamepadReader } from '../../gamepad/GamepadReader';
import { GamepadValue } from './GamepadValue';

export type GamepadProps = {
  gamepad: GamepadReader;
};

export const Gamepad = ({ gamepad }: GamepadProps) => {
  const [running, setRunning] = useState(gamepad.isRunning());
  const [busy, setBusy] = useState(false);
  const [errorText, setErrorText] = useState<string | null>(null);

  const toggleStream = async () => {
    setErrorText(null);
    if (gamepad.isRunning()) {
      gamepad.stop();
      setRunning(false);
      return;
    }
    setBusy(true);
    try {
      await gamepad.start();
      setRunning(true);
    } catch (err) {
      setErrorText(err instanceof Error ? err.message : 'Failed to connect browser gamepad to XOutput.Server.');
    } finally {
      setBusy(false);
    }
  };

  const getAxis = useCallback(
    (idx: number) => () => gamepad.getSnapshot().axes[idx] ?? 0,
    [gamepad]
  );

  const getButton = useCallback(
    (idx: number) => () => gamepad.getSnapshot().buttons[idx]?.value ?? 0,
    [gamepad]
  );

  return (
    <article className="panel" style={{ display: 'flex', flexDirection: 'column', gap: '14px' }}>
      <div style={{ display: 'flex', flexWrap: 'wrap', justifyContent: 'space-between', alignItems: 'center', gap: '10px' }}>
        <div>
          <h2 className="section-title">
            {gamepad.gamepad.id} (Slot {gamepad.gamepad.index})
          </h2>
          <div style={{ fontSize: '0.82rem', color: 'var(--muted)' }}>
            {gamepad.gamepad.axes.length} axes | {gamepad.gamepad.buttons.length} buttons
          </div>
        </div>
        <div style={{ display: 'flex', alignItems: 'center', gap: '10px' }}>
          <span className="status-chip">
            <span className={`status-dot ${running ? 'active' : 'idle'}`} aria-hidden="true" />
            {running ? 'Streaming to Server' : 'Local Only'}
          </span>
          <button
            type="button"
            className={`btn btn-sm ${running ? 'btn-danger' : 'btn-primary'}`}
            disabled={busy}
            onClick={toggleStream}
          >
            {busy ? 'Connecting...' : running ? 'Stop Stream' : 'Stream to Server'}
          </button>
        </div>
      </div>

      {errorText ? (
        <div className="banner banner-error" role="alert">
          <span>{errorText}</span>
        </div>
      ) : null}

      <div>
        <div style={{ fontSize: '0.8rem', fontWeight: 700, color: 'var(--muted)', marginBottom: '8px' }}>Axes</div>
        <div className="telemetry-wrap">
          {gamepad.gamepad.axes.map((_, i) => (
            <GamepadValue key={i} index={i} type="axis" valueGetter={getAxis(i)} />
          ))}
        </div>
      </div>

      <div>
        <div style={{ fontSize: '0.8rem', fontWeight: 700, color: 'var(--muted)', marginBottom: '8px' }}>Buttons</div>
        <div className="telemetry-wrap">
          {gamepad.gamepad.buttons.map((_, i) => (
            <GamepadValue key={i} index={i} type="button" valueGetter={getButton(i)} />
          ))}
        </div>
      </div>
    </article>
  );
};
