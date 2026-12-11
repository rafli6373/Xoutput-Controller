import { useQuery, UseQueryResult } from 'react-query';
import { mappedControllersClient } from '@xoutput/client';
import { MappedControllerInfo, MappedControllerMappingDto } from '@xoutput/api';

export const useMappedControllersQuery = (): UseQueryResult<MappedControllerInfo[]> => {
  return useQuery('get-mapped-controllers', () => mappedControllersClient.getControllers());
};

export const useMappedControllerMappingQuery = (id: string): UseQueryResult<MappedControllerMappingDto> => {
  return useQuery(['get-mapped-controller', id], () => mappedControllersClient.getControllerMapping(id), {
    enabled: Boolean(id),
  });
};
