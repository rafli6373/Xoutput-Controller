import { useQuery, UseQueryResult } from 'react-query';
import { emulationClient, infoClient } from '@xoutput/client';
import { InfoResponse, ListEmulatorsResponse } from '@xoutput/api';

export const useInfoQuery = (): UseQueryResult<InfoResponse> => {
  return useQuery('get-info', () => infoClient.getInfo());
};

export const useEmulatorsQuery = (): UseQueryResult<ListEmulatorsResponse> => {
  return useQuery('get-emulators', () => emulationClient.getInfo());
};
