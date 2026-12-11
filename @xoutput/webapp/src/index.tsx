import './index.scss';

import React from 'react';
import { createRoot } from 'react-dom/client';
import { RootElement } from './ui/RootElement';
import { gamepadService } from './gamepad/GamepadService';

gamepadService.start();

const element = document.getElementById('root');
if (element) {
  const root = createRoot(element);
  root.render(<RootElement />);
}
