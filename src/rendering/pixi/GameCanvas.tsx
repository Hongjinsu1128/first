import { useEffect, useRef } from "react";
import { useRuntime } from "../../app/runtime/RuntimeContext";
import { useStoreSnapshot } from "../../ui/hooks/useStoreSnapshot";
import { createPixiApp } from "./createPixiApp";

export function GameCanvas() {
  const runtime = useRuntime();
  const { core } = useStoreSnapshot(runtime.state);
  const hostRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    const host = hostRef.current;
    if (!host || !core) return;
    const handle = createPixiApp(host, core, runtime.ui);
    return () => handle.destroy();
  }, [core, runtime.ui]);

  return <div ref={hostRef} className="map-host" />;
}
