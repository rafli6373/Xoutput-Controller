import React from 'react';
import { Link } from 'react-router-dom';
import { Dpad } from './dpad';
import { Slider } from './slider';
import { Button } from './button';
import { Axis } from './axis';
import { WebSocketService, WebSocketSession } from '@xoutput/client';
import { Square } from './square';
import { EventHolder } from '../../events/eventholder';
import { TranslatedText as TT } from '../TranslatedText';
import { Ds4FeedbackResponse, MessageBase } from '@xoutput/api';

interface EmulationState {
  loading: boolean;
  errorMessage: string | null;
}

export interface EmulationProps {
  deviceType: string;
  emulator: string;
}

export class Ds4Emulation extends React.Component<EmulationProps, EmulationState> {
  private eventHolder: EventHolder;
  private websocket: WebSocketService;
  private websocketSession?: WebSocketSession;
  private unmounted = false;
  private mouseMove = (event: Event) => this.eventHolder.mouseMove(event as unknown as React.MouseEvent);
  private mouseUp = () => this.eventHolder.mouseEnd();
  private touchMove = (event: TouchEvent) => this.handleTouchEvent(event, (t: Touch) => this.eventHolder.touchMove(t));
  private touchEnd = (event: TouchEvent) => this.handleTouchEvent(event, (t) => this.eventHolder.touchEnd(t));
  private touchCancel = () => this.eventHolder.touchEndAll();

  constructor(props: Readonly<EmulationProps>) {
    super(props);
    this.state = {
      loading: true,
      errorMessage: null,
    };
  }

  private handleTouchEvent(event: TouchEvent, action: (t: Touch) => void) {
    Array.from(event.changedTouches).forEach((t) => {
      action(t);
    });
    if (event.cancelable) {
      event.preventDefault();
    }
  }

  componentDidMount() {
    this.unmounted = false;
    this.eventHolder = new EventHolder();
    this.websocket = new WebSocketService();
    this.websocket
      .connect(`${this.props.deviceType}/${this.props.emulator}`, (data) => this.onData(data))
      .then((s) => {
        if (this.unmounted) {
          s.close();
          return;
        }
        this.websocketSession = s;
        document.addEventListener('mousemove', this.mouseMove, false);
        document.addEventListener('mouseup', this.mouseUp, false);
        document.addEventListener('touchmove', this.touchMove, { passive: false });
        document.addEventListener('touchend', this.touchEnd, { passive: false });
        document.addEventListener('touchcancel', this.touchCancel, false);
        this.setState({ loading: false, errorMessage: null });
      })
      .catch((err) => {
        if (!this.unmounted) {
          this.setState({
            loading: false,
            errorMessage: err instanceof Error ? err.message : 'Unable to start DualShock 4 virtual controller WebSocket session.',
          });
        }
      });
    document.querySelector('html')?.classList.add('fullscreen');
  }

  componentWillUnmount() {
    this.unmounted = true;
    document.removeEventListener('mousemove', this.mouseMove, false);
    document.removeEventListener('mouseup', this.mouseUp, false);
    document.removeEventListener('touchmove', this.touchMove);
    document.removeEventListener('touchend', this.touchEnd);
    document.removeEventListener('touchcancel', this.touchCancel, false);
    this.websocketSession?.close();
    document.querySelector('html')?.classList.remove('fullscreen');
    if (document.fullscreenElement) {
      document.exitFullscreen().catch((): void => {
        // Ignore fullscreen exit rejection during unmount
      });
    }
  }

  openFullscreen() {
    const rootEl = document.querySelector('.root');
    if (rootEl && rootEl.requestFullscreen) {
      rootEl.requestFullscreen().catch((err) => {
        this.websocketSession?.sendDebug(String(err));
      });
    }
  }

  private onData(data: MessageBase) {
    if (data.type === 'Ds4Feedback') {
      const feedback = data as Ds4FeedbackResponse;
      if (navigator.vibrate) {
        if (feedback.smallForceFeedback > 0 || feedback.bigForceFeedback > 0) {
          navigator.vibrate(250);
        } else {
          navigator.vibrate(0);
        }
      }
    }
  }

  render() {
    if (this.state.loading) {
      return (
        <div className="main-content" style={{ maxWidth: '640px' }}>
          <div className="state-box" role="status" aria-live="polite">
            <h1 className="page-title">Connecting DualShock 4 Web Gamepad...</h1>
            <p>Opening WebSocket channel to {this.props.emulator}.</p>
            <Link to="/web-controller" className="btn">
              Cancel &amp; Return
            </Link>
          </div>
        </div>
      );
    }

    if (this.state.errorMessage || !this.websocketSession) {
      return (
        <div className="main-content" style={{ maxWidth: '640px' }}>
          <div className="state-box" role="alert">
            <h1 className="page-title">Could not start DualShock 4 Web Gamepad</h1>
            <p>{this.state.errorMessage ?? 'WebSocket connection failed.'}</p>
            <Link to="/web-controller" className="btn btn-primary">
              Return to Web Gamepad Launcher
            </Link>
          </div>
        </div>
      );
    }

    const emulator = 'Ds4Input';
    return (
      <div className="root">
        <Slider
          input="L2"
          style={{ gridColumn: 'span 10', gridRow: 'span 5' }}
          eventHolder={this.eventHolder}
          websocket={this.websocketSession}
          emulator={emulator}
        />
        <Slider
          input="R2"
          style={{ gridColumn: 'span 10', gridRow: 'span 5' }}
          eventHolder={this.eventHolder}
          websocket={this.websocketSession}
          emulator={emulator}
          inverted={true}
        />

        <Dpad
          style={{ gridColumn: 'span 7', gridRow: 'span 8' }}
          eventHolder={this.eventHolder}
          websocket={this.websocketSession}
          emulator={emulator}
        />
        <Square style={{ gridColumn: 'span 7', gridRow: 'span 8' }}>
          <div>
            <Button input="Share" circle={true} eventHolder={this.eventHolder} websocket={this.websocketSession} emulator={emulator} />
          </div>
          <div>
            <button type="button" className="fullscreen button circle" onClick={() => this.openFullscreen()}>
              <span className="inner">
                <TT text="Fullscreen" />
              </span>
            </button>
          </div>
          <div>
            <Button input="Options" circle={true} eventHolder={this.eventHolder} websocket={this.websocketSession} emulator={emulator} />
          </div>
          <div></div>
          <div>
            <Button input="Ps" circle={true} eventHolder={this.eventHolder} websocket={this.websocketSession} emulator={emulator} />
          </div>
          <div></div>
          <div>
            <Button input="L3" circle={true} eventHolder={this.eventHolder} websocket={this.websocketSession} emulator={emulator} />
          </div>
          <div>
            <Link to="/web-controller" className="button circle" style={{ textDecoration: 'none' }} aria-label="Exit Web Gamepad">
              <span className="inner">Exit</span>
            </Link>
          </div>
          <div>
            <Button input="R3" circle={true} eventHolder={this.eventHolder} websocket={this.websocketSession} emulator={emulator} />
          </div>
        </Square>
        <Square style={{ gridColumn: 'span 6', gridRow: 'span 8' }}>
          <div></div>
          <div>
            <Button
              input="Triangle"
              circle={true}
              style={{ backgroundColor: '#15803D', color: '#FFFFFF', borderColor: '#FFFFFF' }}
              eventHolder={this.eventHolder}
              websocket={this.websocketSession}
              emulator={emulator}
            />
          </div>
          <div></div>
          <div>
            <Button
              input="Square"
              circle={true}
              style={{ backgroundColor: '#9D174D', color: '#FFFFFF', borderColor: '#FFFFFF' }}
              eventHolder={this.eventHolder}
              websocket={this.websocketSession}
              emulator={emulator}
            />
          </div>
          <div></div>
          <div>
            <Button
              input="Circle"
              circle={true}
              style={{ backgroundColor: '#B91C1C', color: '#FFFFFF', borderColor: '#FFFFFF' }}
              eventHolder={this.eventHolder}
              websocket={this.websocketSession}
              emulator={emulator}
            />
          </div>
          <div></div>
          <div>
            <Button
              input="Cross"
              circle={true}
              style={{ backgroundColor: '#1D4ED8', color: '#FFFFFF', borderColor: '#FFFFFF' }}
              eventHolder={this.eventHolder}
              websocket={this.websocketSession}
              emulator={emulator}
            />
          </div>
          <div></div>
        </Square>

        <Button
          input="L1"
          style={{ gridColumn: 'span 4', gridRow: 'span 7' }}
          eventHolder={this.eventHolder}
          websocket={this.websocketSession}
          emulator={emulator}
        />
        <Axis
          input="L"
          style={{ gridColumn: 'span 6', gridRow: 'span 7' }}
          eventHolder={this.eventHolder}
          websocket={this.websocketSession}
          emulator={emulator}
        />
        <Axis
          input="R"
          style={{ gridColumn: 'span 6', gridRow: 'span 7' }}
          eventHolder={this.eventHolder}
          websocket={this.websocketSession}
          emulator={emulator}
        />
        <Button
          input="R1"
          style={{ gridColumn: 'span 4', gridRow: 'span 7' }}
          eventHolder={this.eventHolder}
          websocket={this.websocketSession}
          emulator={emulator}
        />
      </div>
    );
  }
}
