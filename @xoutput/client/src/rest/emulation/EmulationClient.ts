import { ListEmulatorsResponse } from '@xoutput/api';
import { http } from '../http';

export const emulationClient = {
  getInfo(): Promise<ListEmulatorsResponse> {
    return http.get<ListEmulatorsResponse>('/emulators');
  },
};
