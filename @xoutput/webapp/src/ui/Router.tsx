import React from 'react';
import { Route, Routes, useParams, Link } from 'react-router-dom';
import { AppShell } from './AppShell';
import { MappedControllers } from './mapping/MappedControllers';
import { MappedControllerEditor } from './mapping/MappedControllerEditor';
import { EmulatedControllers } from './emulation/EmulatedControllers';
import { WebControllerLauncher } from './emulation/WebControllerLauncher';
import { XboxEmulation } from './emulation/xbox';
import { Ds4Emulation } from './emulation/ds4';
import { InputDevices } from './input/InputDevices';
import { InputDevice } from './input/InputDevice';
import { InputReader } from './input/InputReader';
import { Notifications } from './notifications/Notifications';

const InputDeviceRoute = () => {
  const { id } = useParams<{ id: string }>();
  return <InputDevice id={decodeURIComponent(id ?? '')} />;
};

const MappedControllerEditorRoute = () => {
  const { id } = useParams<{ id: string }>();
  return <MappedControllerEditor id={decodeURIComponent(id ?? '')} />;
};

const WebControllerPlayRoute = () => {
  const { deviceType, emulator } = useParams<{ deviceType: string; emulator: string }>();
  if (deviceType === 'SonyDualShock4') {
    return <Ds4Emulation deviceType={deviceType} emulator={emulator ?? 'ViGEm'} />;
  }
  return <XboxEmulation deviceType={deviceType ?? 'MicrosoftXbox360'} emulator={emulator ?? 'ViGEm'} />;
};

const NotFoundPage = () => (
  <div className="state-box">
    <h1 id="main-content" tabIndex={-1} className="page-title">
      Page Not Found
    </h1>
    <p>This route does not exist in XOutput.</p>
    <Link to="/" className="btn btn-primary">
      Return to Mapped Controllers
    </Link>
  </div>
);

export const Router = () => (
  <Routes>
    <Route path="/play/:deviceType/:emulator" element={<WebControllerPlayRoute />} />
    <Route
      path="*"
      element={
        <AppShell>
          <Routes>
            <Route path="/" element={<MappedControllers />} />
            <Route path="/mapped/controllers" element={<MappedControllers />} />
            <Route path="/mapped/controllers/:id" element={<MappedControllerEditorRoute />} />
            <Route path="/emulated/controllers" element={<EmulatedControllers />} />
            <Route path="/inputs" element={<InputDevices />} />
            <Route path="/inputs/:id" element={<InputDeviceRoute />} />
            <Route path="/web-controller" element={<WebControllerLauncher />} />
            <Route path="/inputreader" element={<InputReader />} />
            <Route path="/notifications" element={<Notifications />} />
            <Route path="*" element={<NotFoundPage />} />
          </Routes>
        </AppShell>
      }
    />
  </Routes>
);
