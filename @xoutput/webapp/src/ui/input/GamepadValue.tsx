import React, { useEffect, useState } from 'react';

export type GamepadValueProps = {
  index: number;
  type: 'button' | 'axis' | 'slider' | 'dpad';
  valueGetter: () => number;
};

const PREFIX: Record<GamepadValueProps['type'], string> = {
  button: 'B',
  axis: 'A',
  slider: 'S',
  dpad: 'D',
};

export const GamepadValue = ({ index, type, valueGetter }: GamepadValueProps) => {
  const [value, setValue] = useState(0);

  useEffect(() => {
    const intervalId = window.setInterval(() => {
      const next = valueGetter();
      setValue(Number.isFinite(next) ? next : 0);
    }, 50);
    return () => {
      window.clearInterval(intervalId);
    };
  }, [valueGetter]);

  const normalized = type === 'axis' ? (value + 1) / 2 : value;
  const pct = Math.max(0, Math.min(100, Math.round(normalized * 100)));

  return (
    <div className="telemetry-cell">
      <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: '0.78rem' }}>
        <span style={{ fontWeight: 700 }}>
          {PREFIX[type]}
          {index}
        </span>
        <span className="tabular" style={{ color: 'var(--muted)' }}>
          {value.toFixed(2)}
        </span>
      </div>
      <div className="meter-track" aria-hidden="true">
        <div className="meter-fill" style={{ width: `${pct}%` }} />
      </div>
    </div>
  );
};
