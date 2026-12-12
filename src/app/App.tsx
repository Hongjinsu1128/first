import { useRuntime } from "./runtime/RuntimeContext";
import { useStoreSnapshot } from "../ui/hooks/useStoreSnapshot";
import { Hud } from "../ui/hud/Hud";

function BootScreen({ title, detail, action }: { title: string; detail: string; action?: { label: string; run: () => void } }) {
  return (
    <main className="boot-screen">
      <section className="boot-card">
        <h1>ELDORIA</h1>
        <h2>{title}</h2>
        <p>{detail}</p>
        {action && <button type="button" onClick={action.run}>{action.label}</button>}
      </section>
    </main>
  );
}

export function App() {
  const runtime = useRuntime();
  const state = useStoreSnapshot(runtime.state);

  if (state.screen === "loading") {
    return <BootScreen title="저장 데이터 확인 중" detail="브라우저 저장소를 확인하고 있습니다." />;
  }
  if (state.screen === "new-game") {
    return <BootScreen title="새로운 여정" detail="저장된 게임이 없습니다. 새 게임을 시작할 수 있습니다." action={{ label: "새 게임 시작", run: runtime.startNewGame }} />;
  }
  if (state.screen === "error") {
    const detail = state.loadResult?.kind === "corrupt"
      ? "저장 데이터가 손상되어 자동으로 덮어쓰지 않았습니다."
      : state.loadResult?.kind === "unsupported_version"
        ? "이 저장 데이터는 현재 버전에서 지원하지 않습니다. 데이터를 보존했습니다."
        : "브라우저 저장소에 접근할 수 없습니다. 저장 데이터는 변경하지 않았습니다.";
    return <BootScreen title="게임 데이터를 불러오지 못했습니다" detail={detail} action={{ label: "다시 확인", run: () => void runtime.boot() }} />;
  }
  return <Hud />;
}
