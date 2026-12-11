import React, { useEffect, useState } from 'react';
import { gamepadService } from '../../gamepad/GamepadService';
import { GamepadReader } from '../../gamepad/GamepadReader';
import { Gamepad } from './Gamepad';

export const InputReader = () => {
  const available = gamepadService.isAvailable();
  const [gamepads, setGamepads] = useState<GamepadReader[]>(() => (available ? gamepadService.getGamepads() : []));

  useEffect(() => {
    if (!available) return;
    const listener = (nextGamepads: GamepadReader[]) => {
      setGamepads([...nextGamepads]);
    };
    gamepadService.addChangeListener(listener);
    setGamepads([...gamepadService.getGamepads()]);
    return () => {
      gamepadService.removeChangeListener(listener);
    };
  }, [available]);

  return (
    <>
      <div className="page-header">
        <div>
          <p className="page-kicker">05 / BROWSER GAMEPAD READER</p>
          <h1 id="main-content" tabIndex={-1} className="page-title">
            Browser Gamepad Reader
          </h1>
          <p className="page-desc">
            Read controllers directly via the browser Gamepad API and stream them to XOutput.Server without opening the desktop app.
          </p>
        </div>
      </div>

      {!available ? (
        <div className="banner banner-error" role="alert">
          <span>
            This browser does not support the Gamepad API.{' '}
            <a
              href="https://developer.mozilla.org/en-US/docs/Web/API/Gamepad_API/Using_the_Gamepad_API#browser_compatibility"
              target="_blank"
              rel="noreferrer"
              style={{ color: 'var(--accent)' }}
            >
              Check browser compatibility on MDN
            </a>
            .
          </span>
        </div>
      ) : (
        <>
          <div className="banner banner-info" role="status">
            <span>If your controller is plugged in but does not appear below, press any button or move an analog stick to wake the browser Gamepad API.</span>
          </div>

          {gamepads.length === 0 ? (
            <div className="state-box">
              <h2>Waiting for browser gamepad input</h2>
              <p>
                Connect a USB or Bluetooth controller and press a button while this tab is focused. Once detected, click Stream to Server so you can map it to Xbox 360 or DualShock 4.
              </p>
            </div>
          ) : (
            <div style={{ display: 'flex', flexDirection: 'column', gap: '16px' }}>
              {gamepads.map((gamepad) => (
                <Gamepad key={gamepad.gamepad.index} gamepad={gamepad} />
              ))}
            </div>
          )}
        </>
      )}
    </>
  );
};
