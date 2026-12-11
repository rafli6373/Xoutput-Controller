import {
  CreateMappedControllerRequest,
  MappedControllerInfo,
  MappedControllerMappingDto,
  UpdateMappedControllerMappingRequest,
} from '@xoutput/api';
import { http } from '../http';

export const mappedControllersClient = {
  getControllers() {
    return http.get<MappedControllerInfo[]>('/mapped/controllers');
  },
  getControllerMapping(id: string) {
    return http.get<MappedControllerMappingDto>(`/mapped/controllers/${encodeURIComponent(id)}`);
  },
  createController(request: CreateMappedControllerRequest) {
    return http.put<MappedControllerInfo>('/mapped/controllers', request);
  },
  updateControllerMapping(id: string, request: UpdateMappedControllerMappingRequest) {
    return http.put<MappedControllerMappingDto>(`/mapped/controllers/${encodeURIComponent(id)}/mapping`, request);
  },
  autoMapController(id: string, inputDeviceId: string) {
    return http.post<MappedControllerMappingDto>(
      `/mapped/controllers/${encodeURIComponent(id)}/automap/${encodeURIComponent(inputDeviceId)}`
    );
  },
  startController(id: string) {
    return http.put(`/mapped/controllers/${encodeURIComponent(id)}/active`);
  },
  stopController(id: string) {
    return http.delete(`/mapped/controllers/${encodeURIComponent(id)}/active`);
  },
  deleteController(id: string) {
    return http.delete(`/mapped/controllers/${encodeURIComponent(id)}`);
  },
};
