import React from 'react';
import { HashRouter } from 'react-router-dom';
import { QueryClient, QueryClientProvider } from 'react-query';
import { Router } from './Router';

const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      retry: 1,
      refetchOnWindowFocus: false,
    },
  },
});

export const RootElement = () => (
  <HashRouter>
    <QueryClientProvider client={queryClient}>
      <Router />
    </QueryClientProvider>
  </HashRouter>
);

export default RootElement;
