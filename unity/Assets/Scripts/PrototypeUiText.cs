using System;
using System.Collections.Generic;

namespace Eldoria.WorldPrototype
{
    /// <summary>
    /// Korean presentation strings for the player-facing campaign HUD.
    /// This class only transforms displayed text; it does not alter simulation identifiers or save data.
    /// </summary>
    public static class PrototypeUiText
    {
        private static readonly Dictionary<string, string> Exact = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "DOMESTIC", "내정" },
            { "DOMESTIC *", "내정 *" },
            { "WORLD MAP", "세계지도" },
            { "WORLD MAP *", "세계지도 *" },
            { "SAVE", "저장" },
            { "LOAD", "불러오기" },
            { "NEW", "새 게임" },
            { "PAUSE", "일시정지" },
            { "RESUME", "재개" },
            { "CLOSE", "닫기" },
            { "CHECK", "검사" },
            { "HIDE LOG", "기록 숨기기" },
            { "CHRONICLE", "연대기" },
            { "VILLAGE OVERVIEW", "정착지 개요" },
            { "SELECTED BUILDING", "선택한 건물" },
            { "QUEUE UPGRADE", "개선 예약" },
            { "Choose a building to inspect its 3D model.", "건물을 선택하면 상세 정보와 모습을 확인할 수 있습니다." },
            { "Walls increase garrison protection. Defensive works improve the settlement's military infrastructure.", "성벽은 주둔군 방어력을 높이고 방어 시설은 정착지의 군사 기반을 강화합니다." },
            { "Recruit Spearmen", "창병 모집" },
            { "Recruit Archers", "궁병 모집" },
            { "spearmen recruited.", "명의 창병을 모집했습니다." },
            { "archers recruited.", "명의 궁병을 모집했습니다." },
            { "Recruitment unavailable.", "모집할 수 없습니다." },
            { "MAP KEY: GOLD BORDER = YOUR REALM  |  CITY MARKER = SETTLEMENT  |  CLICK A TILE TO INSPECT.  Facility levels cap at 5.", "지도 안내: 금색 테두리는 우리 왕국, 도시 표식은 정착지입니다. 타일을 클릭해 정보를 확인하세요. 건물 최대 레벨은 5입니다." },
            { "Campaign saved.", "캠페인을 저장했습니다." },
            { "Campaign loaded.", "캠페인을 불러왔습니다." },
            { "Save failed; see Console.", "저장 실패: 오류 기록을 확인하세요." },
            { "Load failed; no valid save was restored.", "불러오기 실패: 유효한 저장 파일을 복원하지 못했습니다." },
            { "CAMPAIGN INTEGRITY CHECK", "캠페인 무결성 검사" },
            { "CAMPAIGN CONCLUDED", "캠페인 종료" },
            { "START A NEW CAMPAIGN?", "새 캠페인을 시작할까요?" },
            { "The current campaign in memory will be replaced. A new campaign save will be created.", "현재 캠페인이 새 캠페인으로 교체되며 새 저장 파일이 만들어집니다." },
            { "CONFIRM NEW CAMPAIGN", "새 캠페인 시작" },
            { "CANCEL", "취소" },
            { "New campaign started and saved.", "새 캠페인을 시작하고 저장했습니다." },
            { "New campaign started, but saving failed; check Console before closing the game.", "새 캠페인을 시작했지만 저장에 실패했습니다. 게임을 종료하기 전에 오류 기록을 확인하세요." },
            { "Campaign saved to this device.", "캠페인을 이 기기에 저장했습니다." },
            { "FIELD COMMAND", "야전군 지휘" },
            { "Select a tile on the map, then issue a march order here. For hostile territory, declare war first and click a bordering enemy tile.", "지도에서 목적지를 선택하고 행군 명령을 내리세요. 적 영토를 공격하려면 먼저 선전포고한 뒤 인접한 적 타일을 선택하세요." },
            { "YOUR FIELD ARMY", "우리 야전군" },
            { "FIELD ARMY POSITION", "야전군 위치" },
            { "Garrisons defend their own settlements; only the field army marches and campaigns.", "주둔군은 정착지를 방어하며, 행군과 원정은 야전군만 수행합니다." },
            { "FRONTIER INTELLIGENCE", "적 전선 정보" },
            { "This holding is behind the enemy frontier. Capture an adjacent border tile before planning an attack.", "이 영토는 적 전선 후방에 있습니다. 공격을 계획하기 전에 인접한 경계 타일을 점령하세요." },
            { "BATTLE ORDER", "전투 명령" },
            { "Raid", "약탈" },
            { "1 Raid", "1 약탈" },
            { "Raid ✓", "약탈 ✓" },
            { "Skirmish", "견제전" },
            { "2 Skirmish", "2 견제전" },
            { "Skirmish ✓", "견제전 ✓" },
            { "Assault", "강습" },
            { "3 Assault", "3 강습" },
            { "Assault ✓", "강습 ✓" },
            { "Vassal Strike", "봉신 출전" },
            { "4 Vassal Strike", "4 봉신 출전" },
            { "Vassal Strike ✓", "봉신 출전 ✓" },
            { "RECRUITMENT  /  RESOURCES", "병력 모집 / 자원" },
            { "Recruitment consumes food and materials; food upkeep is charged each campaign hour.", "병력 모집에는 식량과 자원이 소모되며 캠페인 시간마다 식량 유지비가 부과됩니다." },
            { "LATEST ENCOUNTER", "최근 전투" },
            { "BATTLE LOG", "전투 기록" },
            { "No battles recorded.", "기록된 전투가 없습니다." },
            { "No battles have been recorded.", "기록된 전투가 없습니다." },
            { "NEXT HOSTILE FRONTIER", "인접 적 전선" },
            { "Adjacent war targets reachable from this realm holding:", "이 영토에서 진격할 수 있는 인접한 적 영토:" },
            { "Select", "선택" },
            { "REALM ROSTER  /  LIVE TERRITORY", "왕국 목록 / 실시간 영토 현황" },
            { "FACTION", "세력" },
            { "RANK", "작위" },
            { "POLITICAL STATUS", "정치 상태" },
            { "LAND", "영토" },
            { "SITES", "정착지" },
            { "CAP", "수도" },
            { "ELIMINATED", "멸망" },
            { "INDEPENDENT", "독립" },
            { "VASSAL OF", "봉신:" },
            { "LAND = owned map tiles  /  SITES = placed settlements  /  CAP = capital sites", "영토 = 소유 타일 / 정착지 = 건설된 정착지 / 수도 = 수도 거점" },
            { "SOVEREIGN RELATIONS", "주권국 관계" },
            { "YOUR OVERLORD", "우리 종주국" },
            { "Declare Independence", "독립 선언" },
            { "Declare War", "선전포고" },
            { "Offer Vassalage", "봉신 제안" },
            { "Tribute Policy", "공물 정책" },
            { "Release Vassal", "봉신 해방" },
            { "Non-Aggression", "불가침 조약" },
            { "Trade Pact", "교역 조약" },
            { "Alliance", "동맹" },
            { "Break Treaty", "조약 파기" },
            { "No neighboring sovereigns. Expand your frontier to establish contact.", "인접한 주권국이 없습니다. 영토를 확장해 다른 세력과 접촉하세요." },
            { "ACTIVE WARS", "진행 중인 전쟁" },
            { "No active wars.", "진행 중인 전쟁이 없습니다." },
            { "White Peace", "무조건 평화" },
            { "Peace + Land", "영토 양도 평화" },
            { "CAMPAIGN CHRONICLE", "캠페인 연대기" },
            { "WORLD EVENTS", "세계 사건" },
            { "No campaign events have been recorded yet.", "아직 기록된 캠페인 사건이 없습니다." },
            { "RECENT BATTLES", "최근 전투" },
            { "The chronicle has no recorded battles yet.", "연대기에 기록된 전투가 없습니다." },
            { "WORLD", "세계" },
            { "PAUSED", "일시정지" },
            { "SPACE  PAUSE   /   F5  QUICK SAVE", "스페이스: 일시정지 / F5: 빠른 저장" },
            { "Select the army to begin.", "야전군을 선택하세요." },
            { "The campaign has ended; field orders are disabled.", "캠페인이 종료되어 야전군 명령을 내릴 수 없습니다." },
            { "The field army has no surviving units.", "야전군에 생존 병력이 없습니다." },
            { "The player realm is not available for construction.", "우리 왕국은 현재 건설 명령을 내릴 수 없습니다." },
            { "The player realm is not available for recruitment.", "우리 왕국은 현재 병력을 모집할 수 없습니다." },
            { "The field army is unavailable.", "야전군을 찾을 수 없습니다." },
            { "This holding is already under your control.", "이 영토는 이미 우리 왕국의 지배하에 있습니다." },
            { "The outpost is already captured.", "전초기지는 이미 점령했습니다." },
            { "Settlement walls fortified.", "정착지 성벽을 강화했습니다." },
            { "Defensive works improved.", "방어 시설을 개선했습니다." },
            { "Wall upgrade failed.", "성벽 강화에 실패했습니다." },
            { "Defensive upgrade failed.", "방어 시설 강화에 실패했습니다." },
            { "Construction order failed: check resources and queue capacity.", "건설 명령 실패: 자원과 건설 대기열을 확인하세요." },
            { "selected in the village.", "정착지에서 선택했습니다." },
            { " in Diplomacy before attacking this garrison.", "에 대해 공격 전에 외교 화면에서 선전포고해야 합니다." },
            { " in Diplomacy before attacking.", "에 대해 공격 전에 외교 화면에서 선전포고해야 합니다." },
            { "The selected frontier holding is no longer available.", "선택한 전선 영토는 더 이상 이용할 수 없습니다." },
            { "The route is no longer valid.", "이동 경로가 더 이상 유효하지 않습니다." },
            { "The saved route could not be restored.", "저장된 이동 경로를 복원하지 못했습니다." },
            { "Unknown settlement facility.", "알 수 없는 정착지 시설입니다." },
            { "Army rallied at a friendly settlement.", "아군 정착지에서 야전군을 재편성했습니다." },
            { "Simulation resumed.", "시뮬레이션을 재개했습니다." },
            { "Simulation paused.", "시뮬레이션을 일시정지했습니다." },
            { "Your field army has been defeated. Select a friendly settlement and recruit troops to reconstitute it.", "야전군이 전멸했습니다. 아군 정착지에서 병사를 모집하면 야전군이 재편성됩니다." },
            { "Saved army order is waiting for the world to finish loading.", "저장된 야전군 명령은 세계 로딩이 끝날 때까지 대기합니다." },
            { "Saved army destination is no longer reachable; issue a new order.", "저장된 야전군 목적지에 더 이상 도달할 수 없습니다. 새 명령을 내려주세요." },
            { "Campaign territory data is unavailable; the garrison cannot be engaged.", "캠페인 영토 정보를 사용할 수 없어 주둔군과 교전할 수 없습니다." },
            { "Advance to an adjacent enemy frontier before engaging this garrison.", "이 주둔군과 교전하기 전에 인접한 적 전선으로 진격하세요." },
            { "Move the field army to this enemy frontier before engaging its garrison.", "주둔군과 교전하기 전에 야전군을 적 전선으로 이동시키세요." },
            { "Advance through adjacent frontier tiles before targeting this holding.", "이 영토를 공격하기 전에 인접한 전선 타일을 확보하세요." },
            { "The selected frontier holding is no longer available.", "선택한 전선 영토는 더 이상 이용할 수 없습니다." },
            { "No safe land route to the enemy frontier.", "적 전선으로 이동할 안전한 육상 경로가 없습니다." },
            { "Army selected. Click friendly land to move or a hostile frontier to attack.", "야전군을 선택했습니다. 아군 영토를 클릭하면 이동하고 적 전선을 클릭하면 공격합니다." },
            { "Click near your army to select it.", "야전군 근처를 클릭해 선택하세요." },
            { "A* route found. Moving to destination.", "이동 경로를 찾았습니다. 목적지로 이동합니다." },
            { "No safe land route to that destination.", "목적지까지 이동할 안전한 육상 경로가 없습니다." },
            { "Orders must target visible land terrain.", "명령은 확인 가능한 육지 지형을 대상으로 해야 합니다." },
            { "This outpost is already under your control.", "이 전초기지는 이미 우리 왕국의 지배하에 있습니다." },
            { "The outpost garrison is already defeated; capture its legal frontier tile to claim the territory.", "전초기지 주둔군은 이미 패배했습니다. 해당 영토와 연결된 전선을 점령해야 영토를 확보할 수 있습니다." },
            { "A Grand Lord or King with direct vassals is required for a vassal strike.", "봉신 출전을 지휘하려면 직속 봉신을 거느린 대영주 또는 왕이어야 합니다." },
            { "No loyal vassals answered the strike request.", "출전 요청에 응답한 충성스러운 봉신이 없습니다." },
            { "March halted: the route is no longer inside friendly or legally contested territory.", "아군 또는 적법한 교전 영토를 벗어나 행군이 중단되었습니다." },
            { "Attack march cancelled: the frontier is no longer a valid war target.", "해당 전선이 더 이상 공격 대상이 아니므로 공격 행군을 취소했습니다." },
            { "Army arrived.", "야전군이 목적지에 도착했습니다." },
            { "The selected frontier is no longer a valid war target.", "선택한 전선은 더 이상 공격 대상이 아닙니다." },
            { "Unknown settlement facility.", "알 수 없는 정착지 시설입니다." },
            { "Construction order queued. ", "건설 명령을 대기열에 등록했습니다. " },
            { "Adjacent frontier claimed.", "인접한 변경 영토를 점령했습니다." },
            { "Command selected:", "명령 선택:" },
            { "Command:", "명령:" },
            { "ENEMY ATTACK:", "적의 공격:" },
            { "Our losses", "아군 손실" },
            { "Enemy losses", "적군 손실" },
            { "OUTPOST CAPTURED", "전초기지 점령" },
            { "GARRISON DEFEATED; TERRITORY NOT TRANSFERRED", "주둔군 격파; 영토 이전 실패" },
            { "Encounter resolved", "전투 종료" },
            { "Garrison defeated", "주둔군 격파" },
            { "Friendly survivors", "아군 생존 병력" },
            { "VASSAL DEFENSE", "봉신 방어 지원" },
            { "VASSALS", "봉신 지원" },
            { "Losses", "손실" },
            { "Loyalty", "충성도" },
            { "Wall", "성벽" },
            { "Building", "방어 시설" },
            { "DEPLOYED", "배치됨" },
            { "MARCHING", "이동 중" },
            { "ATTACK MARCH", "공격 행군 중" }
        };

        public static string Localize(string value)
        {
            if (string.IsNullOrEmpty(value)) return value;
            string exact;
            if (Exact.TryGetValue(value, out exact)) return exact;

            string localized = value;
            foreach (KeyValuePair<string, string> pair in Exact)
            {
                if (pair.Key.Length >= 4 && localized.IndexOf(pair.Key, StringComparison.Ordinal) >= 0)
                    localized = localized.Replace(pair.Key, pair.Value);
            }

            localized = localized.Replace("attacker", "공격군")
                .Replace("defender", "방어군")
                .Replace("PAUSED", "일시정지")
                .Replace("INDEPENDENT", "독립")
                .Replace("ELIMINATED", "멸망")
                .Replace("VASSAL OF", "봉신:")
                .Replace("TILE", "타일")
                .Replace("OWNED", "소유")
                .Replace("PAUSE", "일시정지")
                .Replace("QUICK SAVE", "빠른 저장")
                .Replace("FIELD ARMY", "야전군")
                .Replace("GARRISON", "주둔군")
                .Replace("SPEARMEN", "창병")
                .Replace("ARCHERS", "궁병")
                .Replace("CAVALRY", "기병")
                .Replace("TREBUCHET", "투석기")
                .Replace("BATTERING RAM", "공성추")
                .Replace("RAID", "약탈")
                .Replace("SKIRMISH", "견제전")
                .Replace("ASSAULT", "강습")
                .Replace("VASSAL STRIKE", "봉신 출전")
                .Replace("VASSAL_STRIKE", "봉신 출전");
            return localized;
        }
    }
}
