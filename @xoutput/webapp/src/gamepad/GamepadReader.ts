import {
  InputDeviceDetailsRequest,
  InputDeviceDetailsRequestType,
  InputDeviceFeedbackResponse,
  InputDeviceInputRequestType,
  SourceTypes,
  TargetTypes,
} from '@xoutput/api';
import { inputDeviceClient, InputDeviceMessageSender, WebSocketSession } from '@xoutput/client';

const idPrefix = Math.round(Math.random() * 900_000_000 + 100_000_000).toString(36);

const AXIS_TYPES: SourceTypes[] = ['AxisX', 'AxisY', 'AxisX', 'AxisY', 'AxisZ', 'AxisZ'];
const AXIS_NAMES: string[] = ['X', 'Y', 'Rx', 'Ry', 'Z', 'Rz'];

function clamp01(v: number): number {
  if (!Number.isFinite(v)) return 0.5;
  return Math.max(0, Math.min(1, v));
}

export class GamepadReader {
  private intervalId?: ReturnType<typeof setInterval>;
  private session?: WebSocketSession<InputDeviceMessageSender>;

  constructor(public gamepad: Gamepad) {}

  getSnapshot(): Gamepad {
    if (typeof navigator !== 'undefined' && typeof navigator.getGamepads === 'function') {
      const live = navigator.getGamepads()[this.gamepad.index];
      if (live) {
        this.gamepad = live;
        return live;
      }
    }
    return this.gamepad;
  }

  start(intervalMs = 16): Promise<void> {
    if (this.intervalId) {
      return Promise.resolve();
    }
    const snap = this.getSnapshot();
    const buttons = snap.buttons.map((_, i) => ({
      id: i,
      name: `B${i}`,
      type: 'Button' as SourceTypes,
    }));
    const axes = snap.axes.map((_, i) => ({
      id: 1000 + i,
      name: AXIS_NAMES[i] ?? `A${i}`,
      type: AXIS_TYPES[i] ?? ('AxisX' as SourceTypes),
    }));
    const sources = buttons.concat(axes);
    const actuators = ((snap as unknown as { hapticActuators?: unknown[] }).hapticActuators ?? []);
    const targets = actuators.map((_, i) => ({
      id: i,
      name: `Motor ${i + 1}`,
      type: 'ForceFeedback' as TargetTypes,
    }));
    const details: InputDeviceDetailsRequest = {
      type: InputDeviceDetailsRequestType,
      id: `${idPrefix}-${snap.index}`,
      name: snap.id || `Browser Gamepad ${snap.index}`,
      sources,
      targets,
      inputApi: 'GamepadApi',
    };
    return inputDeviceClient
      .connect(details, (feedback: InputDeviceFeedbackResponse) => {
        const current = this.getSnapshot() as unknown as {
          vibrationActuator?: {
            playEffect?: (type: string, params: Record<string, number>) => Promise<unknown>;
          };
        };
        if (current.vibrationActuator?.playEffect && feedback.targets.length > 0) {
          const strong = clamp01(feedback.targets[0]?.value ?? 0);
          const weak = clamp01(feedback.targets[1]?.value ?? strong);
          current.vibrationActuator
            .playEffect('dual-rumble', {
              duration: 120,
              strongMagnitude: strong,
              weakMagnitude: weak,
            })
            .catch((): void => {
              // Vibration actuator may not be permitted without user gesture
            });
        }
      })
      .then((session) => {
        this.session = session;
        this.intervalId = setInterval(() => {
          if (!this.session?.isReady()) {
            return;
          }
          const live = this.getSnapshot();
          const btnValues = live.buttons.map((button, i) => ({
            id: i,
            value: clamp01(button.value),
          }));
          const axisValues = live.axes.map((axis, i) => ({
            id: 1000 + i,
            value: clamp01((axis + 1) / 2),
          }));
          this.session.sendInput({
            type: InputDeviceInputRequestType,
            inputs: btnValues.concat(axisValues),
          });
        }, intervalMs);
      });
  }

  isRunning(): boolean {
    return Boolean(this.intervalId);
  }

  stop(): void {
    if (this.intervalId) {
      clearInterval(this.intervalId);
      this.intervalId = undefined;
    }
    if (this.session) {
      this.session.close();
      this.session = undefined;
    }
  }
}
