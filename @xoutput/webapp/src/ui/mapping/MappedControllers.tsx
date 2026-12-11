import React, { useRef, useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { MappedControllerInfo } from '@xoutput/api';
import { mappedControllersClient } from '@xoutput/client';
import { useMappedControllersQuery } from '../../queries/useMappedControllersQuery';
import { useInputsQuery } from '../../queries/useInputsQuery';
import { useEmulatorsQuery } from '../../queries/useSystemQueries';
import { AsyncState } from '../components/AsyncState';

export const MappedControllers = () => {
  const navigate = useNavigate();
  const { data: controllers, isLoading, isSuccess, error, refetch } = useMappedControllersQuery();
  const { data: inputDevices } = useInputsQuery();
  const { data: emulators } = useEmulatorsQuery();

  const createDialogRef = useRef<HTMLDialogElement>(null);
  const deleteDialogRef = useRef<HTMLDialogElement>(null);

  const [newName, setNewName] = useState('');
  const [newDeviceType, setNewDeviceType] = useState<'MicrosoftXbox360' | 'SonyDualShock4'>('MicrosoftXbox360');
  const [autoMapDeviceId, setAutoMapDeviceId] = useState('');
  const [pendingDelete, setPendingDelete] = useState<MappedControllerInfo | null>(null);
  const [busyId, setBusyId] = useState<string | null>(null);
  const [submitting, setSubmitting] = useState(false);
  const [banner, setBanner] = useState<{ kind: 'success' | 'error'; text: string } | null>(null);

  const vigemReady = Boolean(emulators?.ViGEm?.installed);
  const scpReady = Boolean(emulators?.SCPToolkit?.installed);
  const hasAnyEmulator = vigemReady || scpReady;

  const openCreateModal = () => {
    setNewName(`Controller ${(controllers?.length ?? 0) + 1}`);
    setNewDeviceType('MicrosoftXbox360');
    setAutoMapDeviceId(inputDevices?.[0]?.id ?? '');
    createDialogRef.current?.showModal();
  };

  const closeCreateModal = () => {
    createDialogRef.current?.close();
  };

  const handleCreateSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    const trimmed = newName.trim();
    if (!trimmed) {
      setBanner({ kind: 'error', text: 'Controller name is required.' });
      return;
    }
    setSubmitting(true);
    setBanner(null);
    try {
      const created = await mappedControllersClient.createController({
        name: trimmed,
        deviceType: newDeviceType,
      });
      if (autoMapDeviceId) {
        await mappedControllersClient.autoMapController(created.id, autoMapDeviceId);
      }
      await refetch();
      closeCreateModal();
      setBanner({ kind: 'success', text: `Created "${created.name}".` });
      navigate(`/mapped/controllers/${encodeURIComponent(created.id)}`);
    } catch (err) {
      setBanner({
        kind: 'error',
        text: err instanceof Error ? err.message : 'Failed to create controller.',
      });
    } finally {
      setSubmitting(false);
    }
  };

  const handleToggleActive = async (controller: MappedControllerInfo) => {
    setBusyId(controller.id);
    setBanner(null);
    try {
      if (controller.active) {
        await mappedControllersClient.stopController(controller.id);
        setBanner({ kind: 'success', text: `Stopped "${controller.name}".` });
      } else {
        await mappedControllersClient.startController(controller.id);
        setBanner({ kind: 'success', text: `Started "${controller.name}".` });
      }
      await refetch();
    } catch (err) {
      setBanner({
        kind: 'error',
        text: err instanceof Error ? err.message : 'Failed to change emulation state.',
      });
    } finally {
      setBusyId(null);
    }
  };

  const openDeleteModal = (controller: MappedControllerInfo) => {
    setPendingDelete(controller);
    deleteDialogRef.current?.showModal();
  };

  const confirmDelete = async () => {
    if (!pendingDelete) return;
    setBusyId(pendingDelete.id);
    setBanner(null);
    try {
      await mappedControllersClient.deleteController(pendingDelete.id);
      deleteDialogRef.current?.close();
      setBanner({ kind: 'success', text: `Deleted "${pendingDelete.name}".` });
      setPendingDelete(null);
      await refetch();
    } catch (err) {
      setBanner({
        kind: 'error',
        text: err instanceof Error ? err.message : 'Failed to delete controller.',
      });
    } finally {
      setBusyId(null);
    }
  };

  const activeCount = (controllers ?? []).filter((c) => c.active).length;

  return (
    <>
      <div className="page-header">
        <div>
          <p className="page-kicker">01 / CONTROLLERS</p>
          <h1 id="main-content" tabIndex={-1} className="page-title">
            Mapped Controllers
          </h1>
          <p className="page-desc">
            Create virtual Xbox 360 or DualShock 4 controllers, apply auto-mapping, and calibrate analog axes including RX and RY.
          </p>
        </div>
        <button type="button" className="btn btn-primary" onClick={openCreateModal}>
          Create Controller
        </button>
      </div>

      {!hasAnyEmulator && emulators ? (
        <div className="banner banner-error" role="alert">
          <span>
            No virtual gamepad driver detected. Install ViGEmBus to start virtual Xbox 360 or DualShock 4 controllers.
          </span>
        </div>
      ) : null}

      {banner ? (
        <div
          className={`banner ${banner.kind === 'error' ? 'banner-error' : 'banner-success'}`}
          role={banner.kind === 'error' ? 'alert' : 'status'}
          aria-live={banner.kind === 'error' ? 'assertive' : 'polite'}
        >
          <span>{banner.text}</span>
          <button type="button" className="btn btn-sm" onClick={() => setBanner(null)}>
            Dismiss
          </button>
        </div>
      ) : null}

      <div className="panel" style={{ display: 'flex', flexWrap: 'wrap', gap: '16px', alignItems: 'center', justifyContent: 'space-between' }}>
        <div style={{ display: 'flex', flexWrap: 'wrap', gap: '12px' }}>
          <span className="status-chip tabular">
            <span className={`status-dot ${activeCount > 0 ? 'active' : 'idle'}`} aria-hidden="true" />
            Emulating: {activeCount} / {controllers?.length ?? 0}
          </span>
          <span className="status-chip tabular">
            <span className={`status-dot ${(inputDevices?.length ?? 0) > 0 ? 'active' : 'warn'}`} aria-hidden="true" />
            Connected Input Devices: {inputDevices?.length ?? 0}
          </span>
        </div>
        <Link to="/inputs" className="btn btn-sm">
          Inspect Input Hardware
        </Link>
      </div>

      <AsyncState
        isLoading={isLoading}
        isSuccess={isSuccess}
        error={error}
        loadingLabel="Loading mapped controllers..."
        onRetry={() => refetch()}
      >
        {() => {
          const list = controllers ?? [];
          if (list.length === 0) {
            return (
              <div className="state-box">
                <h2>No mapped controllers configured yet</h2>
                <p>
                  Create a virtual Xbox 360 or DualShock 4 controller to bind your DirectInput, RawInput, or browser gamepad inputs.
                </p>
                <button type="button" className="btn btn-primary" onClick={openCreateModal}>
                  Create First Controller
                </button>
              </div>
            );
          }

          return (
            <div className="grid-cards">
              {list.map((c) => {
                const isBusy = busyId === c.id;
                const deviceLabel = c.deviceType === 'SonyDualShock4' ? 'Sony DualShock 4' : 'Microsoft Xbox 360';
                return (
                  <article key={c.id} className="panel" style={{ display: 'flex', flexDirection: 'column', gap: '14px' }}>
                    <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start', gap: '10px' }}>
                      <div>
                        <h2 className="section-title">{c.name}</h2>
                        <p style={{ margin: '4px 0 0', fontSize: '0.82rem', color: 'var(--muted)' }}>
                          {deviceLabel}
                          {c.emulator ? ` (${c.emulator})` : ''}
                        </p>
                      </div>
                      <span className="status-chip">
                        <span className={`status-dot ${c.active ? 'active' : 'idle'}`} aria-hidden="true" />
                        {c.active ? 'Active' : 'Stopped'}
                      </span>
                    </div>

                    <div style={{ display: 'flex', flexWrap: 'wrap', gap: '8px', marginTop: 'auto' }}>
                      <button
                        type="button"
                        className={`btn btn-sm ${c.active ? '' : 'btn-primary'}`}
                        disabled={isBusy || (!c.active && !hasAnyEmulator)}
                        onClick={() => handleToggleActive(c)}
                      >
                        {isBusy ? 'Working...' : c.active ? 'Stop Emulation' : 'Start Emulation'}
                      </button>
                      <Link to={`/mapped/controllers/${encodeURIComponent(c.id)}`} className="btn btn-sm">
                        Configure Mapping
                      </Link>
                      <button
                        type="button"
                        className="btn btn-sm btn-danger"
                        disabled={isBusy}
                        aria-label={`Delete ${c.name}`}
                        onClick={() => openDeleteModal(c)}
                      >
                        Delete
                      </button>
                    </div>
                  </article>
                );
              })}
            </div>
          );
        }}
      </AsyncState>

      {/* Native Create Controller Dialog */}
      <dialog
        ref={createDialogRef}
        className="app-dialog"
        aria-labelledby="create-controller-title"
        onClick={(e) => {
          if (e.target === createDialogRef.current) {
            closeCreateModal();
          }
        }}
      >
        <form className="dialog-inner" onSubmit={handleCreateSubmit}>
          <h1 id="create-controller-title" className="dialog-title">
            Create Mapped Controller
          </h1>

          <div className="field">
            <label htmlFor="new-controller-name">Controller Name</label>
            <input
              id="new-controller-name"
              className="input"
              type="text"
              required
              autoFocus
              value={newName}
              onChange={(e) => setNewName(e.target.value)}
              placeholder="e.g. Player 1 Gamepad"
            />
          </div>

          <div className="field">
            <label htmlFor="new-controller-type">Virtual Controller Type</label>
            <select
              id="new-controller-type"
              className="select"
              value={newDeviceType}
              onChange={(e) => setNewDeviceType(e.target.value as 'MicrosoftXbox360' | 'SonyDualShock4')}
            >
              <option value="MicrosoftXbox360">Microsoft Xbox 360 (XInput)</option>
              <option value="SonyDualShock4">Sony DualShock 4 (ViGEm)</option>
            </select>
          </div>

          <div className="field">
            <label htmlFor="new-controller-automap">Auto-Map Input Device (Optional)</label>
            <span id="automap-hint" className="field-hint">
              Automatically maps sticks (including Z/Rz to RX/RY), D-Pad, buttons, and rumble.
            </span>
            <select
              id="new-controller-automap"
              className="select"
              aria-describedby="automap-hint"
              value={autoMapDeviceId}
              onChange={(e) => setAutoMapDeviceId(e.target.value)}
            >
              <option value="">Manual setup (leave unmapped)</option>
              {(inputDevices ?? []).map((dev) => (
                <option key={dev.id} value={dev.id}>
                  {dev.name} ({dev.deviceApi})
                </option>
              ))}
            </select>
          </div>

          <div className="dialog-actions">
            <button type="button" className="btn" onClick={closeCreateModal} disabled={submitting}>
              Cancel
            </button>
            <button type="submit" className="btn btn-primary" disabled={submitting}>
              {submitting ? 'Creating...' : 'Create Controller'}
            </button>
          </div>
        </form>
      </dialog>

      {/* Native Delete Confirmation Dialog (safe Cancel gets autoFocus) */}
      <dialog
        ref={deleteDialogRef}
        className="app-dialog"
        aria-labelledby="delete-controller-title"
        onClick={(e) => {
          if (e.target === deleteDialogRef.current) {
            deleteDialogRef.current?.close();
          }
        }}
      >
        <div className="dialog-inner">
          <h1 id="delete-controller-title" className="dialog-title">
            Delete Controller?
          </h1>
          <p style={{ margin: 0, color: 'var(--muted)' }}>
            This will stop and remove <strong>{pendingDelete?.name}</strong> and its saved mapping configuration.
          </p>
          <div className="dialog-actions">
            <button type="button" className="btn btn-danger" onClick={confirmDelete} disabled={Boolean(busyId)}>
              {busyId ? 'Deleting...' : 'Delete Permanently'}
            </button>
            <button
              type="button"
              className="btn btn-primary"
              autoFocus
              onClick={() => deleteDialogRef.current?.close()}
            >
              Cancel
            </button>
          </div>
        </div>
      </dialog>
    </>
  );
};
