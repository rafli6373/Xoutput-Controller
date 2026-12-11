import { DeviceTypes } from '../../common/DeviceTypes';

export type EmulatorResponse = {
  installed: boolean;
  supportedDeviceTypes: DeviceTypes[];
};

export type ListEmulatorsResponse = Record<string, EmulatorResponse>;
