import React, { ReactElement } from 'react';
import { AsyncState } from './AsyncState';

export type AsyncProps = {
  isLoading: boolean;
  isSuccess: boolean;
  error: unknown;
  children: () => ReactElement;
  size?: number | string;
};

export const Async = ({ isLoading, isSuccess, error, children }: AsyncProps) => (
  <AsyncState isLoading={isLoading} isSuccess={isSuccess} error={error} loadingLabel="Loading data...">
    {children}
  </AsyncState>
);
