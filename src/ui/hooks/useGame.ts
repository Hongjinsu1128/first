import { useRuntime } from '../../app/runtime/RuntimeContext';
import type { SnapshotView } from '../../app/runtime/coreSeam';
import { useStoreSnapshot } from './useStoreSnapshot';
import type { UiState } from '../../ui-state/uiState';

export function useGameSnapshot(): SnapshotView {
  return useStoreSnapshot(useRuntime().core);
}

export function useUiState(): UiState {
  return useStoreSnapshot(useRuntime().ui);
}
