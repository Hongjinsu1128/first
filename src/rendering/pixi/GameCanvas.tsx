import { useEffect, useRef } from 'react';
import { useRuntime } from '../../app/runtime/RuntimeContext';
import { createPixiApp } from './createPixiApp';

// React ↔ Pixi 경계: 호스트 DOM 연결과 생성/정리만 담당한다. 개발 모드 이중 마운트에서도 짝이 맞는다.
export function GameCanvas() {
  const runtime = useRuntime();
  const hostRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    const host = hostRef.current;
    if (!host) return;
    const handle = createPixiApp(host, runtime);
    return () => handle.destroy();
  }, [runtime]);

  return <div ref={hostRef} className="map-host" />;
}
