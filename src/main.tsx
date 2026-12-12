import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { App } from './app/App';
import { createRuntime } from './app/runtime/runtime';
import { RuntimeProvider } from './app/runtime/RuntimeContext';
import './styles.css';

// Runtime(Core Store + ui-state)은 React 밖에서 한 번만 생성한다 (StrictMode 이중 초기화 방지).
const runtime = createRuntime();

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <RuntimeProvider runtime={runtime}>
      <App />
    </RuntimeProvider>
  </StrictMode>,
);
