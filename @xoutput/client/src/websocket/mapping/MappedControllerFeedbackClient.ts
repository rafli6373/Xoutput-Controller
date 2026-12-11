import { ControllerInputResponse, ControllerInputResponseType } from '@xoutput/api';
import { websocket, WebSocketSession } from '../websocket';

export const mappedControllerFeedbackClient = {
  connect(id: string, onFeedback: (feedback: ControllerInputResponse) => void): Promise<WebSocketSession> {
    return websocket.connect(`MappedController/${encodeURIComponent(id)}`, (data) => {
      if (data.type === ControllerInputResponseType) {
        onFeedback(data as ControllerInputResponse);
      }
    });
  },
};
