using Eldoria;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Text;
using UnityEngine;

namespace Eldoria.WorldPrototype
{
    /// <summary>
    /// Compact strategy-game HUD for campaign resources and settlement construction.
    /// Uses Unity's built-in IMGUI so the prototype has no external UI package dependency.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed partial class PrototypeSettlementHud : MonoBehaviour
    {
        private static readonly string[] FacilityNames =
        {
            "농장", "벌목장", "채석장", "광산", "시장", "목장"
        };

        private static Font koreanUiFont;
        private static readonly string[,] KoreanTextPairs =
        {
            { "CAMPAIGN INTEGRITY CHECK", "캠페인 무결성 검사" },
            { "VILLAGE OVERVIEW", "정착지 관리" },
            { "SELECTED BUILDING", "선택한 건물" },
            { "건설 예약", "개선 예약" },
            { "Fortify Walls", "성벽 강화" },
            { "Defensive Works", "방어 시설" },
            { "GARRISON", "주둔군" },
            { "Recruit Spearmen", "창병 모집" },
            { "Recruit Archers", "궁병 모집" },
            { "MAP KEY:", "지도 안내:" },
            { "GOLD BORDER = YOUR REALM", "금색 테두리 = 우리 왕국" },
            { "CITY MARKER = SETTLEMENT", "도시 표식 = 정착지" },
            { "CLICK A TILE TO INSPECT.", "지역을 클릭해 정보를 확인하세요." },
            { "Facility levels cap at 5.", "건물 최대 레벨은 5입니다." },
            { "CAMPAIGN CONCLUDED", "캠페인 종료" },
            { "START A NEW CAMPAIGN?", "새 캠페인을 시작할까요?" },
            { "The current campaign in memory will be replaced. A new campaign save will be created.", "현재 진행 중인 캠페인을 새 캠페인으로 교체합니다. 새 저장 파일이 만들어집니다." },
            { "CONFIRM NEW CAMPAIGN", "새 캠페인 시작" },
            { "CAMPAIGN CHRONICLE", "캠페인 연대기" },
            { "No campaign events recorded yet.", "아직 기록된 사건이 없습니다." },
            { "REALM COMMAND", "왕국 명령" },
            { "Select a territory", "영토를 선택하세요" },
            { "AT WAR", "전쟁 중" },
            { "FALLEN", "멸망" },
            { "Your realm", "우리 왕국" },
            { "Independent / Foreign", "독립 세력" },
            { "BORDER PEACE", "국경 영토 평화" },
            { "DECLARE WAR", "선전포고" },
            { "OFFER PEACE", "평화 협상" },
            { "OFFER VASSALAGE", "봉신 제안" },
            { "RELEASE VASSAL", "봉신 해방" },
            { "DECLARE INDEPENDENCE", "독립 선언" },
            { "NON-AGGRESSION", "불가침 조약" },
            { "TRADE PACT", "교역 조약" },
            { "AI ARMIES", "세력별 군대" },
            { "SPEARMEN +5", "창병 +5 모집" },
            { "ARCHERS +5", "궁병 +5 모집" },
            { "CAVALRY +2", "기병 +2 모집" },
            { "RAM +1", "공성추 +1 모집" },
            { "CATAPULT +1", "투석기 +1 모집" },
            { "CLAIM FRONTIER", "변경 영토 점령" },
            { "FOUND SETTLEMENT", "정착지 건설" },
            { "MOVE FIELD ARMY TO SELECTED TILE", "선택한 영토로 야전군 이동" },
            { "HISTORIC LEGACY", "옛 왕조" },
            { "RECONSTRUCT FALLEN REALM", "멸망 왕국 재건" },
            { "No fallen realm currently has a valid neutral enclave.", "현재 재건 가능한 중립 거점이 없습니다." },
            { "CAMPAIGN:", "캠페인:" },
            { "CAMPAIGN RESULT", "캠페인 결과" },
            { "VICTORY PATH", "승리 목표" },
            { "KING REQUIREMENTS", "왕 승급 조건" },
            { "RIVAL REALMS", "경쟁 왕국" },
            { "FAMILY HEIRLOOMS", "가문 유물" },
            { "IMPERIAL HEIRLOOMS", "제국 유물" },
            { "Settlements", "정착지" },
            { "Regions", "지역" },
            { "Prestige", "명성" },
            { "CLIMATE", "기후 구역" },
            { "NEXT", "다음 목표" },
            { "Independence", "독립" },
            { "SECURED", "확보" },
            { "PENDING", "미완료" },
            { "OVERLORD", "종주국" },
            { "RANK", "작위" },
            { "KING", "왕" },
            { "LORD", "영주" },
            { "GRANDLORD", "대영주" },
            { "WOOD", "목재" },
            { "STONE", "석재" },
            { "IRON", "철" },
            { "FOOD", "식량" },
            { "GOLD", "금화" },
            { "STOCK", "보유량" },
            { "TURN", "턴" },
            { "FRONTLINE", "전선" },
            { "LOCAL DEFENSE", "지역 방어" },
            { "HOSTILE FIELD ARMY", "적 야전군" },
            { "None adjacent", "인접한 적군 없음" },
            { "additional hostile armies nearby", "개 추가 적군이 인근에 있음" },
            { "SPEAR", "창병" },
            { "ARCHER", "궁병" },
            { "WALL", "성벽" },
            { "WORKS", "방어 시설" },
            { "LOYALTY", "충성도" },
            { "VASSALS", "봉신" },
            { "AVG LOYALTY", "평균 충성도" },
            { "LOYAL", "충성" },
            { "RESTLESS", "불온" },
            { "DISLOYAL", "불충" },
            { "REBELLION", "반란" },
            { "GENEROUS", "관대" },
            { "HARSH", "가혹" },
            { "STANDARD", "표준" },
            { "TARGET", "대상" },
            { "RELATION", "관계" },
            { "SELECTED", "선택됨" },
            { "NO FACILITY", "건물 없음" },
            { "QUEUE", "대기열" },
            { "CONSTRUCTION", "건설" },
            { "In progress:", "진행 중:" },
            { "Next:", "다음:" },
            { "No active orders.", "진행 중인 명령이 없습니다." },
            { "Available at player-owned settlements.", "플레이어 소유 정착지에서 이용할 수 있습니다." },
            { "Select a settlement.", "정착지를 선택하세요." },
            { "order(s)", "건" },
            { "remaining", "남음" },
            { "Unknown facility", "알 수 없는 건물" },
            { "No active wars", "진행 중인 전쟁 없음" },
            { "unavailable", "사용할 수 없음" },
            { "Campaign saved.", "캠페인을 저장했습니다." },
            { "Construction order failed: check resources and queue capacity.", "건설 명령 실패: 자원과 건설 대기열을 확인하세요." },
            { "Wall upgrade failed.", "성벽 개선에 실패했습니다." },
            { "Defensive upgrade failed.", "방어 시설 개선에 실패했습니다." },
            { "Claim failed: requires connected land and W10 F5 G5.", "점령 실패: 연결된 육지와 목재 10 · 식량 5 · 금화 5가 필요합니다." },
            { "New campaign started and saved.", "새 캠페인을 시작하고 저장했습니다." },
            { "New campaign started, but saving failed; check Console before closing the game.", "새 캠페인을 시작했지만 저장에 실패했습니다. 게임을 종료하기 전에 오류 기록을 확인하세요." },
            { "The player realm is not available for construction.", "우리 왕국은 현재 건설 명령을 내릴 수 없습니다." },
            { "The player realm is not available for recruitment.", "우리 왕국은 현재 병력을 모집할 수 없습니다." },
            { "The field army is unavailable.", "야전군을 찾을 수 없습니다." },
            { "The player realm is not available for settlement works.", "우리 왕국은 정착지 건설을 진행할 수 없습니다." },
            { "The player realm must own territory before funding a settlement.", "정착지 건설 자금을 투입하려면 우리 왕국의 영토가 필요합니다." },
            { "Settlement founding failed; resources were not charged. ", "정착지 건설 실패: 자원은 차감되지 않았습니다. " },
            { "Founded ", "정착지를 세웠습니다: " },
            { ". Realm prestige +12.", " · 왕국 명성 +12." },
            { "The campaign reconstruction systems are unavailable.", "왕국 재건 시스템을 사용할 수 없습니다." },
            { "Only an eliminated historic faction can be reconstructed.", "멸망한 역사적 세력만 재건할 수 있습니다." },
            { "Select a land tile while the campaign is running.", "캠페인이 진행 중일 때 육지 타일을 선택하세요." },
            { "Field armies can use this command only for your realm's land. Select an enemy frontier to attack.", "야전군 이동은 우리 왕국 영토에서만 가능합니다. 공격하려면 적 국경을 선택하세요." },
            { "The player field army is unavailable.", "플레이어 야전군을 찾을 수 없습니다." },
            { "Vassalage requires a living, independent foreign sovereign.", "봉신 제안은 생존한 외국 독립 군주에게만 할 수 있습니다." },
            { "Vassalage requires a neighboring sovereign.", "봉신 제안을 하려면 인접한 군주가 필요합니다." },
            { "Invalid AI sovereign target.", "유효하지 않은 AI 군주 대상입니다." },
            { "Vassal accepted. Acceptance score ", "봉신 관계가 수락되었습니다. 수락 점수 " },
            { "Treaties require a living, independent foreign sovereign.", "조약은 생존한 외국 독립 군주와만 체결할 수 있습니다." },
            { "Only a living foreign sovereign can be the other party to a treaty.", "조약 상대는 생존한 외국 군주여야 합니다." },
            { "Diplomacy system is unavailable.", "외교 시스템을 사용할 수 없습니다." },
            { "War can only be declared against a living, independent foreign sovereign.", "선전포고는 생존한 외국 독립 군주에게만 할 수 있습니다." },
            { "An active diplomatic treaty prevents war. Break the treaty first.", "유효한 외교 조약이 전쟁을 막고 있습니다. 먼저 조약을 파기하세요." },
            { "Peace negotiations require a living, independent foreign sovereign.", "평화 협상은 생존한 외국 독립 군주와만 할 수 있습니다." },
            { "War system is unavailable.", "전쟁 시스템을 사용할 수 없습니다." },
            { "Border peace requires a living, independent foreign sovereign.", "국경 영토 양도 평화는 생존한 외국 독립 군주와만 체결할 수 있습니다." },
            { "No friendly settlement is available as a recruitment center.", "병력을 모집할 아군 정착지가 없습니다." },
            { "Your field army was reconstituted at ", "야전군을 재편성했습니다: " },
            { "Recruits from ", "모집 병력이 합류했습니다: " },
            { " joined the field army without interrupting its orders.", " 기존 이동 명령을 유지한 채 야전군에 합류했습니다." },
            { "Save failed; see Console.", "저장 실패: 콘솔 로그를 확인하세요." },
            { "Campaign loaded.", "캠페인을 불러왔습니다." },
            { "Load failed; no valid save was restored.", "불러오기 실패: 유효한 저장 파일이 없습니다." },
            { "CLOSE", "닫기" },
            { "CHECK", "검사" },
            { "HIDE LOG", "기록 숨김" },
            { "CHRONICLE", "연대기" },
            { "PAUSE", "일시정지" },
            { "RESUME", "재개" },
            { "SAVE", "저장" },
            { "LOAD", "불러오기" },
            { "NEW", "새 게임" },
            { "DOMESTIC", "내정" },
            { "WORLD MAP", "세계지도" },
            { "Select one of your settlements to manage its facilities.", "내정 화면에서 우리 정착지를 선택하면 건물을 관리할 수 있습니다." },
            { "Select a player-owned settlement to build.", "건설하려면 우리 왕국의 정착지를 선택하세요." },
            { "This tile has no settlement.", "선택한 영토에는 정착지가 없습니다." },
            { "Orders take ", "건설 소요 시간 " },
            { " campaign hours; production starts after completion.", "시간. 완공 후 생산이 시작됩니다." },
            { "construction queued.", " 건설을 대기열에 추가했습니다." },
            { "construction queued", "건설 대기열에 추가됨" },
            { "selected in the village.", " 선택됨" },
            { "Settlement walls fortified.", "정착지 성벽을 강화했습니다." },
            { "Defensive works improved.", "방어 시설을 개선했습니다." },
            { "upgrade failed.", "개선에 실패했습니다." },
            { "Recruitment unavailable.", "병력을 모집할 수 없습니다." },
            { "recruited.", "명 모집 완료." },
            { "Frontier tile claimed.", "변경 영토를 점령했습니다." },
            { "Field army movement order issued.", "야전군 이동 명령을 내렸습니다." },
            { "Peace concluded with ", "평화 협정 체결: " },
            { "War declared against ", "선전포고 대상: " },
            { "Border peace concluded with ", "국경 영토 양도 평화 체결: " },
            { "Vassalage accepted: ", "봉신 관계 수립: " },
            { "Independence declared.", "독립을 선언했습니다." },
            { "released.", " 해방했습니다." },
            { "Trade pact: ", "교역 조약 체결: " },
            { "Non-aggression treaty: ", "불가침 조약 체결: " },
            { "Field army", "야전군" },
            { "settlement", "정착지" },
            { "realm", "왕국" },
            { "Unknown", "알 수 없음" },
            { "GrandLord", "대영주" },
            { "King", "왕" },
            { "Lord", "영주" },
            { "Your realm has fallen.", "우리 왕국이 멸망했습니다." },
            { "DEFEAT — your sovereign realm has fallen.", "패배 — 우리 왕국이 멸망했습니다." },
            { "VICTORY — your royal coalition has secured continental hegemony.", "승리 — 우리 왕국 연합이 대륙의 패권을 장악했습니다." },
            { "VICTORY", "승리" },
            { "DEFEAT", "패배" },
            { "INPROGRESS", "진행 중" },
            { "MARCHING", "행군 중" },
            { "SUPPORTING", "지원 중" },
            { "REGROUPING", "재정비 중" },
            { "MARCH", "행군" },
            { "REGROUP", "재정비" },
            { "SUPPORT", "지원" },
            { "ATTACK", "공격" },
            { "DEFEND", "방어" },
            { "OCCUPY", "점령" },
            { "CAMPAIGN:", "캠페인:" },
            { "PLAYER claimed frontier tile ", "우리 왕국이 변경 영토를 점령했습니다: " },
            { "PLAYER queued facility ", "우리 왕국이 건설을 예약했습니다: " },
            { "PLAYER recruited ", "우리 왕국이 병력을 모집했습니다: " },
            { "PLAYER raided ", "우리 왕국이 약탈을 감행했습니다: " },
            { " and seized ", " 자원을 획득했습니다: " },
            { " construction at ", " 건설 위치: " },
            { " recruited ", " 병력 모집: " },
            { " claimed frontier tile ", " 변경 영토 점령: " },
            { "  |  ", "  ·  " },
            { "Campaign state is unavailable.", "캠페인 정보를 불러올 수 없습니다." },
            { "Complete the KING rank requirements shown above.", "위 왕 승급 조건을 모두 달성하세요." },
            { "Establish settlements across all four climate zones.", "네 기후 구역 모두에 정착지를 세우세요." },
            { "Defeat every rival realm and its remaining field armies.", "모든 경쟁 왕국의 영토와 잔존 야전군을 격파하세요." },
            { "All victory conditions are met; the campaign will conclude on its next evaluation.", "승리 조건을 모두 달성했습니다. 다음 판정에서 캠페인이 종료됩니다." },
            { "No active realm wars", "진행 중인 왕국 전쟁 없음" },
            { "Political hierarchy unavailable", "외교 체계를 사용할 수 없습니다." },
            { "No valid political realm", "유효한 왕국이 없습니다." },
            { "INVALID / PENDING CLEANUP", "오류 / 정리 대기" },
            { "QUEUED", "전쟁 대기열" },
            { "Serving ", "종주국 " },
            { "No active wars", "진행 중인 전쟁 없음" },
            { "Victory", "승리" },
            { "Defeat", "패배" },
            { "InProgress", "진행 중" },
            { "TILE", "영토" },
            { "ECONOMY", "경제" },
            { "FACILITIES", "시설" },
            { "SHORTAGE", "부족" },
            { "Food shortage", "식량 부족" },
            { "Campaign", "캠페인" },
            { "Choose a resource slot to inspect its level and upgrade.", "건물을 선택하면 마을의 3D 모습과 개선 정보를 확인할 수 있습니다." },
            { "Unclaimed", "미점령" },
            { "Open land", "미개발 영토" },
            { "Snow / Alpine", "설원 / 고산" },
            { "Highland", "고지대" },
            { "Forest", "숲" },
            { "Lowland", "평야" },
            { "Agriculture", "농업" },
            { "Forestry", "임업" },
            { "Mining", "광업" },
            { "Trade", "교역" },
            { "Pastoral", "목축업" },
            { "Unassigned", "미지정" },
            { "Settlement tier", "정착지 등급" },
            { "Population", "인구" },
            { "Development", "개발도" },
            { "Prosperity", "번영도" },
            { "ECONOMY FACILITIES (level)", "경제 시설 (레벨)" },
            { "Imperial relic", "제국 유물" },
            { "Family relic", "가문 유물" },
            { "Claimed turn", "점령 턴" },
            { "Garrison", "주둔군" },
            { "Walls", "성벽" },
            { "Defensive works", "방어 시설" },
            { "Loyalty", "충성도" },
            { "YOUR OVERLORD", "우리 종주국" },
            { "UNKNOWN", "알 수 없음" },
            { "STANDARD 20%", "표준 20%" },
            { "GENEROUS 10%", "관대 10%" },
            { "HARSH 35%", "가혹 35%" },
            { "CANCEL", "취소" },
            { "CLOSE", "닫기" },
            { "Unknown faction", "알 수 없는 세력" },
            { "W10 F5 G5", "목재 10 · 식량 5 · 금화 5" },
            { "THE CONTINENTAL REALM  /  GRAND STRATEGY", "대륙의 왕국  /  대전략" },
            { "OVERVIEW", "개요" },
            { "ECONOMY", "경제" },
            { "MILITARY", "군사" },
            { "DIPLOMACY", "외교" },
            { "WORLD  ", "세계  " },
            { "PAUSED", "일시정지" },
            { "SPACE  PAUSE   /   F5  QUICK SAVE", "Space 일시정지  /  F5 빠른 저장" },
            { "TERRITORY / ARMIES / FRONTIERS", "영토 / 군대 / 국경" },
            { "FIELD ARMY", "야전군" },
            { "Click your army to select it. Click friendly land to march, or a hostile frontier to attack after declaring war. Use 1–4 to change the field command.", "야전군을 클릭해 선택하세요. 아군 영토를 클릭하면 행군하고, 선전포고 후 적 국경을 클릭하면 공격합니다. 1~4 키로 전투 명령을 바꿀 수 있습니다." },
            { "Gold border: your realm  •  City marker: settlement  •  Banner: field army  •  Colored border: faction frontier", "금색 테두리: 우리 왕국  •  도시 표식: 정착지  •  깃발: 야전군  •  색상 경계: 세력 국경" },
            { "The campaign simulation continues while this screen is open.", "이 화면을 열어 두어도 캠페인 시간은 계속 흐릅니다." },
            { "REALM STATUS", "왕국 현황" },
            { "Campaign world is unavailable.", "캠페인 월드를 사용할 수 없습니다." },
            { "SELECTED LAND  /  ", "선택한 영토  /  " },
            { "MAP KEY  /  Castle: capital  •  House: settlement  •  Banner: field army  •  Colored frontier: faction border", "지도 안내  /  성: 수도  •  집: 정착지  •  깃발: 야전군  •  색상 경계: 세력 국경" },
            { "YOUR FIELD FORCE", "우리 야전군 편제" },
            { "Spearmen ", "창병 " },
            { "   Archers ", "   궁병 " },
            { "   Cavalry ", "   기병 " },
            { "Rams ", "공성추 " },
            { "   Catapults ", "   투석기 " },
            { "SELECTED ORDER  ", "선택한 명령  " },
            { "REALM ROSTER  /  LIVE TERRITORY  |  OWNED ", "왕국 명부  /  실시간 영토  ·  보유 " },
            { "FACTION", "세력" },
            { "POLITICAL STATUS", "정치 상태" },
            { "LAND", "영토" },
            { "SITES", "정착지" },
            { "CAP", "수도" },
            { "ELIMINATED", "멸망" },
            { "INDEPENDENT", "독립" },
            { "LAND = owned map tiles  /  SITES = placed settlements  /  CAP = capital sites", "영토 = 보유 타일  /  정착지 = 건설된 정착지  /  수도 = 수도 거점" },
            { "TREASURY & PRODUCTION", "국고 및 생산" },
            { "SELECTED SETTLEMENT", "선택한 정착지" },
            { "Select one of your settlement tiles on the map, then queue a facility. Each facility level uses its configured campaign work hours.", "지도에서 우리 정착지를 선택한 뒤 시설 개선을 예약하세요. 시설 레벨별 설정된 캠페인 시간이 적용됩니다." },
            { "SETTLEMENT WORKS", "정착지 건설" },
            { "Found a permanent settlement on an unbuilt tile in your connected realm. Cost: W60 / S30 / G40.", "연결된 우리 영토의 미개발 타일에 정착지를 세웁니다. 비용: 목재 60 / 석재 30 / 금화 40." },
            { "Found Settlement", "정착지 건설" },
            { "DEVELOPMENT", "개발" },
            { "Lumber", "벌목장" },
            { "Orders enter the same settlement construction queue used by AI factions. Production begins after completion.", "건설 명령은 AI 세력과 동일한 정착지 대기열에 등록되며, 완공 후 생산이 시작됩니다." },
            { "CAMPAIGN SAVE", "캠페인 저장" },
            { "Save World", "저장" },
            { "Load World", "불러오기" },
            { "Campaign saved to this device.", "이 기기에 캠페인을 저장했습니다." },
            { "Save failed. The previous campaign file was preserved.", "저장에 실패했습니다. 이전 캠페인 파일은 보존했습니다." },
            { "Saved world loaded.", "저장된 캠페인을 불러왔습니다." },
            { "No valid saved world found.", "유효한 저장 파일을 찾을 수 없습니다." },
            { "NEXT HOSTILE FRONTIER", "다음 적 국경" },
            { "Adjacent war targets reachable from this realm holding:", "현재 영토에서 공격할 수 있는 인접 전쟁 대상:" },
            { "Select", "선택" },
            { "FIELD COMMAND", "야전군 명령" },
            { "Select a tile on the map, then issue a march order here. For hostile territory, declare war first and click a bordering enemy tile.", "지도에서 목적지를 선택한 뒤 여기서 행군 명령을 내리세요. 적 영토로 진격하려면 먼저 선전포고하고 국경의 적 타일을 선택해야 합니다." },
            { "March to Selected Friendly Tile", "선택한 아군 영토로 행군" },
            { "Select Army", "야전군 선택" },
            { "Field army selected. Choose a destination on the map.", "야전군을 선택했습니다. 지도에서 목적지를 고르세요." },
            { "UNCLAIMED", "미점령" },
            { "DEPLOYED", "배치" },
            { "ATTACK MARCH", "공격 행군" },
            { "FIELD ARMY POSITION", "야전군 위치" },
            { "REALM MILITARY POWER", "왕국 군사력" },
            { "FORTIFICATIONS", "요새화" },
            { "Garrisons defend their own settlements; only the field army marches and campaigns.", "주둔군은 정착지를 방어하며, 행군과 원정은 야전군만 수행합니다." },
            { "FRONTIER INTELLIGENCE", "전선 정보" },
            { "This holding is behind the enemy frontier. Capture an adjacent border tile before planning an attack.", "이 영토는 적 전선 뒤편입니다. 공격을 계획하기 전에 인접한 국경 타일을 점령하세요." },
            { "BATTLE ORDER", "전투 명령" },
            { "Raid", "약탈" },
            { "Skirmish", "교전" },
            { "Assault", "총공격" },
            { "Vassal Strike", "봉신군 출정" },
            { "RECRUITMENT  /  RESOURCES", "병력 모집  /  자원" },
            { "Battering Ram", "공성추" },
            { "Trebuchet", "투석기" },
            { "Recruitment consumes food and materials; food upkeep is charged each campaign hour.", "병력 모집은 식량과 자원을 소모하며, 식량 유지비는 캠페인 시간마다 차감됩니다." },
            { "Claim Frontier  /  W10 F5 G5", "변경 영토 점령  /  목재 10 · 식량 5 · 금화 5" },
            { "Adjacent frontier claimed.", "인접한 변경 영토를 점령했습니다." },
            { "Need W10 F5 G5 and a reachable unclaimed tile.", "목재 10 · 식량 5 · 금화 5와 점령 가능한 인접 타일이 필요합니다." },
            { "LATEST ENCOUNTER", "최근 전투" },
            { "No battles yet.", "아직 전투 기록이 없습니다." },
            { "BATTLE LOG", "전투 기록" },
            { "No battles recorded.", "전투 기록이 없습니다." },
            { "SOVEREIGN RELATIONS", "주권 외교" },
            { "Declare Independence", "독립 선언" },
            { "Declare War", "선전포고" },
            { "Offer Vassalage", "봉신 제안" },
            { "Tribute Policy", "공물 정책" },
            { "Non-Aggression", "불가침 조약" },
            { "Alliance", "동맹" },
            { "Break Treaty", "조약 파기" },
            { "No neighboring sovereigns. Expand your frontier to establish contact.", "인접한 독립 세력이 없습니다. 국경을 확장해 외교 접촉을 시작하세요." },
            { "ACTIVE WARS", "진행 중인 전쟁" },
            { "No active wars.", "진행 중인 전쟁이 없습니다." },
            { "White Peace", "무조건 평화" },
            { "Peace + Land", "영토 양도 평화" },
            { "CAMPAIGN CHRONICLE", "캠페인 연대기" },
            { "WORLD EVENTS", "세계 사건" },
            { "No campaign events have been recorded yet.", "아직 기록된 캠페인 사건이 없습니다." },
            { "RECENT BATTLES", "최근 전투" },
            { "The chronicle has no recorded battles yet.", "연대기에 기록된 전투가 없습니다." },
            { "MY STATUS", "우리 왕국 현황" },
            { "TERRITORY UNAVAILABLE", "영토 정보 없음" },
            { "CAPITAL LOST", "수도 상실" },
            { "CAPITAL", "수도" },
            { "ARMY", "군대" },
            { "POLITICS", "정치" },
            { "FACTIONS", "세력" },
            { "FREE", "독립" },
            { "AI GL", "AI 대영주" },
            { "YOU", "우리 왕국" },
            { "DIRECT VASSALS", "직속 봉신" },
            { "AI NATIONS", "AI 국가" },
            { "AI SOVEREIGNS", "AI 주권국" },
            { "FOOD ALERT", "식량 부족 경고" },
            { "COMBINED FORCE", "총 병력" },
            { "ACTIVE", "활성" },
            { "HISTORICAL WARS", "역사적 전쟁" },
            { "WAR SYSTEM", "전쟁 체계" },
            { "TREATIES", "조약" },
            { "NAP", "불가침" },
            { "TRADE", "교역" },
            { "ALLIANCE", "동맹" },
            { "DIPLOMACY", "외교" },
            { "invalid faction", "잘못된 세력" },
            { "NO ACTIVE TREATIES", "유효한 조약 없음" },
            { "REL", "관계도" },
            { "H LEFT", "시간 남음" },
            { "CLIMATE SETTLEMENTS", "기후 구역별 정착지" },
            { "TERRITORY", "영토" },
            { "UNCLAIMED", "미점령" },
            { "FAMILY", "가문" },
            { "IMPERIAL", "제국" },
            { "POWER", "전투력" },
            { "FIELD", "야전군" },
            { "FORT", "요새" },
            { "MILITARY COMPARISON", "군사력 비교" },
            { "The campaign has ended; field orders are disabled.", "캠페인이 종료되어 야전군 명령을 내릴 수 없습니다." },
            { "The field army has no surviving units.", "야전군에 생존 병력이 없습니다." },
            { "The selected destination is invalid.", "선택한 목적지가 올바르지 않습니다." },
            { "No safe land route to the selected tile.", "선택한 영토로 이동할 수 있는 안전한 육상 경로가 없습니다." },
            { "Marching to the selected friendly tile.", "선택한 아군 영토로 행군 중입니다." },
            { "ATTACK MARCH", "공격 행군" },
            { "RAID", "약탈" },
            { "SKIRMISH", "교전" },
            { "ASSAULT", "총공격" },
            { "VASSAL_STRIKE", "봉신군 출정" },
            { "declared war on ", "에 선전포고했습니다: " },
            { "ended the war", "전쟁을 종결했습니다" },
            { "REALM VASSALS", "왕국 봉신" },
            { "REALM VASSALS: none", "왕국 봉신: 없음" },
            { "DIRECT CAPACITY", "직속 봉신 수용 한도" },
            { "DISCONTENT", "불만도" },
            { "DIS ", "불만 " },
            { "POLICY", "정책" },
            { "Generous", "관대" },
            { "Standard", "표준" },
            { "Harsh", "가혹" },
            { "NONAGGRESSION", "불가침" },
            { "TRADEPACT", "교역" },
            { "ALLIANCE", "동맹" },
            { "NO ACTIVE TREATIES", "유효한 조약 없음" },
            { "H LEFT", "시간 남음" },
            { "CAPACITY", "수용 한도" },
            { "HISTORICAL", "역사적" },
            { "CLIMATE:", "기후 구역:" },
            { "MY STATUS", "우리 왕국 현황" },
            { "FACTIONS:", "세력:" },
            { "REALM:", "왕국:" },
            { "TREATIES:", "조약:" },
            { "MILITARY COMPARISON:", "군사력 비교:" },
            { "WAR SYSTEM:", "전쟁 체계:" },
            { "ACTIVE WARS", "진행 중인 전쟁" },
            { "HISTORICAL WARS", "역사적 전쟁" },
            { "ACTIVE WARS ", "진행 중인 전쟁 " },
            { "ELIMINATED", "멸망" },
            { "FOOD ALERT", "식량 부족 경고" },
            { "COMBINED FORCE", "총 병력" },
            { "CAPITAL LOST", "수도 상실" },
            { "CAPITAL (", "수도 (" },
            { "MY STATUS  /  ", "우리 왕국 현황  /  " },
            { "TERRITORY UNAVAILABLE", "영토 정보 없음" },
            { "No battles recorded.", "전투 기록이 없습니다." },
            { "No battles yet.", "아직 전투 기록이 없습니다." },
            { "The struggle for the continent continues.", "대륙의 패권을 향한 투쟁이 계속됩니다." },
            { "Unknown unit", "알 수 없는 병종" },
            { "Unknown unit type.", "알 수 없는 병종입니다." },
            { "Recruitment data is unavailable.", "병력 모집 정보를 사용할 수 없습니다." },
            { "Insufficient resources for ", "병력 모집 자원이 부족합니다: " },
            { "Recruited ", "모집 완료: " },
            { "Battle orders prepared.", "전투 명령을 준비했습니다." },
            { "Select the army to begin.", "야전군을 선택하세요." },
            { "HEAVY WALLS: NO SIEGE ENGINES", "견고한 성벽: 공성 병기가 필요합니다." },
            { "SIEGE ENGINES", "공성 병기" },
            { "FORECAST FAVORS ATTACKER", "공격군 우세 예상" },
            { "FORECAST FAVORS DEFENDER", "방어군 우세 예상" },
            { "FORECAST EVEN", "전력 비슷함" },
            { "CAPTURE CONDITIONS MET", "점령 조건 충족 예상" },
            { "CAPTURE NOT CONFIRMED", "점령 여부 불확실" },
            { "NO CAPTURE ATTEMPT", "영토 점령 시도 없음" },
            { "BATTLE PLAN vs ", "전투 예측 · 상대 " },
            { "OUR POWER", "우리 전투력" },
            { "TERRAIN", "지형" },
            { "EST. LOSSES US", "예상 아군 손실" },
            { "THEM", "적군" },
            { "WALL DAMAGE", "성벽 피해" },
            { "BUILDING DAMAGE", "건물 피해" },
            { "ORDER", "명령" },
            { "LOCAL FORCE ESTIMATE: VASSAL LEVIES EXCLUDED", "현지 병력 기준 · 봉신 지원군 제외" },
            { "OUTPOST CAPTURED", "전초기지 점령" },
            { "GARRISON DEFEATED; TERRITORY NOT TRANSFERRED", "주둔군 격파 · 영토 소유권은 유지됨" },
            { "Encounter resolved", "교전 종료" },
            { "Garrison defeated", "주둔군 격파" },
            { "ENEMY ATTACK", "적의 공격" },
            { "Our losses", "아군 손실" },
            { "Enemy losses", "적군 손실" },
            { "VASSAL DEFENSE", "봉신 방어군" },
            { "Friendly survivors", "아군 생존 병력" },
            { "The selected frontier is no longer a valid war target.", "선택한 국경 영토는 더 이상 유효한 전쟁 목표가 아닙니다." },
            { "A Grand Lord or King with direct vassals is required for a vassal strike.", "봉신군 출정에는 직속 봉신을 거느린 대영주 또는 왕이 필요합니다." },
            { "The campaign has ended; field orders are disabled.", "캠페인이 종료되어 야전군 명령을 내릴 수 없습니다." },
            { "The field army has no surviving units.", "야전군에 생존 병력이 없습니다." },
            { "Your field army has been defeated. Select a friendly settlement and recruit troops to reconstitute it.", "야전군이 전멸했습니다. 아군 정착지를 선택해 병력을 모집하면 야전군을 재편성할 수 있습니다." },
            { "Army rallied at a friendly settlement.", "아군 정착지에서 야전군을 재집결했습니다." },
            { "Saved army order is waiting for the world to finish loading.", "월드 로딩이 끝나면 저장된 야전군 명령을 복원합니다." },
            { "Saved army destination is no longer reachable; issue a new order.", "저장된 목적지로 이동할 수 없습니다. 새 이동 명령을 내려주세요." },
            { "Saved frontier attack restored. Resuming march.", "저장된 국경 공격 명령을 복원했습니다. 행군을 재개합니다." },
            { "Saved army order restored. Resuming march.", "저장된 야전군 명령을 복원했습니다. 행군을 재개합니다." },
            { "Command: Raid", "명령: 약탈" },
            { "Command: Skirmish", "명령: 교전" },
            { "Command: Full assault", "명령: 총공격" },
            { "Command: Vassal strike", "명령: 봉신군 출정" },
            { "Campaign territory data is unavailable; the garrison cannot be engaged.", "캠페인 영토 정보를 사용할 수 없어 주둔군과 교전할 수 없습니다." },
            { "No safe land route to the enemy frontier.", "적 국경까지 이동할 수 있는 안전한 육상 경로가 없습니다." },
            { "Marching to the enemy frontier. Battle resolves on arrival.", "적 국경으로 행군 중입니다. 도착하면 전투가 진행됩니다." },
            { "Campaign defense resolved.", "캠페인 방어전이 종료되었습니다." },
            { "Simulation resumed.", "시간 진행을 재개했습니다." },
            { "Simulation paused.", "시간 진행을 멈췄습니다." },
            { "Quick save completed.", "빠른 저장을 완료했습니다." },
            { "Quick save failed; previous save preserved.", "빠른 저장에 실패했습니다. 이전 저장 파일은 보존했습니다." },
            { "Declare war on ", "선전포고가 필요합니다: " },
            { " in Diplomacy before attacking this garrison.", " 외교 탭에서 선전포고한 뒤 이 주둔군을 공격하세요." },
            { " in Diplomacy before attacking.", " 외교 탭에서 선전포고한 뒤 공격하세요." },
            { "Advance to an adjacent enemy frontier before engaging this garrison.", "이 주둔군과 교전하려면 인접한 적 국경까지 진격해야 합니다." },
            { "Move the field army to this enemy frontier before engaging its garrison.", "주둔군과 교전하려면 야전군을 이 적 국경으로 이동시키세요." },
            { "Advance through adjacent frontier tiles before targeting this holding.", "이 영토를 공격하려면 인접한 국경 타일부터 점령하세요." },
            { "The selected frontier holding is no longer available.", "선택한 국경 영토는 더 이상 이용할 수 없습니다." },
            { "Army selected. Click friendly land to move or a hostile frontier to attack.", "야전군을 선택했습니다. 아군 영토를 클릭해 이동하거나 적 국경을 클릭해 공격하세요." },
            { "Click near your army to select it.", "야전군 근처를 클릭하면 선택할 수 있습니다." },
            { "A* route found. Moving to destination.", "이동 경로를 찾았습니다. 목적지로 이동합니다." },
            { "No safe land route to that destination.", "목적지까지 안전한 육상 경로가 없습니다." },
            { "Orders must target visible land terrain.", "이동 명령은 지도에 표시된 육지를 대상으로 해야 합니다." },
            { "This outpost is already under your control.", "이 전초기지는 이미 우리 왕국의 영토입니다." },
            { "The outpost garrison is already defeated; capture its legal frontier tile to claim the territory.", "전초기지 주둔군은 이미 격파했습니다. 점령 가능한 국경 타일을 확보해 영토를 차지하세요." },
            { "No loyal vassals answered the strike request.", "출정 요청에 응답한 충성 봉신군이 없습니다." },
            { "March halted: the route is no longer inside friendly or legally contested territory.", "행군 중단: 이동 경로가 아군 또는 합법적으로 교전 중인 영토를 벗어났습니다." },
            { "Attack march cancelled: the frontier is no longer a valid war target.", "공격 행군 취소: 해당 국경은 더 이상 유효한 전쟁 목표가 아닙니다." },
            { "Army arrived.", "야전군이 목적지에 도착했습니다." },
            { "Command selected: ", "전투 명령 선택: " },
            { ". Select a hostile frontier tile or garrison.", ". 적 국경 타일 또는 주둔군을 선택하세요." },
            { "Construction order queued. ", "건설 명령을 대기열에 추가했습니다. " },
            { "Captured Outpost", "전초기지 점령" },
            { "OUTPOST CAPTURED", "전초기지 점령" },
            { "CAPTURED: ", "점령: " },
            { "CAPTURE BLOCKED: ", "점령 불가: " },
            { "OUR LOSSES", "아군 손실" },
            { "GARRISON LOSSES", "주둔군 손실" },
            { "ENEMY VASSAL LEVIES", "적 봉신 징집군" },
            { "VASSAL DEFENSE", "봉신 방어군" },
            { "VASSAL +", "봉신 지원 +" },
            { "RATIONS -", "식량 소모 -" },
            { "LEVY LOSSES -", "징집군 손실 -" },
            { "WITHDRAWING TO FRIENDLY LAND", "아군 영토로 후퇴 중" },
            { "LOOT W", "전리품 목재 " },
            { "SIEGE -W", "공성 피해 · 목재 -" },
            { "-WORKS", " · 방어 시설 피해" },
            { "plains", "평야" },
            { "forest", "숲" },
            { "highland", "고지대" },
            { "snow", "설원" },
            { "PLAINS", "평야" },
            { "FOREST", "숲" },
            { "HIGHLAND", "고지대" },
            { "SNOW", "설원" },
            { "MOUNTAIN", "산악" },
            { "attacker", "공격군" },
            { "defender", "방어군" },
            { "DAMAGE", "피해" },
            { "SURVIVORS", "생존 병력" },
            { "none", "없음" },
            { "None", "없음" },
            { "SELECTED TILE", "선택한 영토" },
            { "MAP KEY", "지도 안내" },
            { "Losses", "손실" },
            { "Wall ", "성벽 " },
            { "Building Damage", "건물 피해" },
            { "Building ", "건물 " },
            { "Field ", "야전군 " },
            { "Order ", "명령 " },
            { "Vassals ", "봉신 " },
            { "Vassal ", "봉신 " },
            { "Rams ", "공성추 " },
            { "Catapults ", "투석기 " },
            { "Spear ", "창병 " },
            { "Archer ", "궁병 " },
            { "REMAIN", "잔여" },
            { "SIEGE", "공성" },
            { "YOUR FIELD ARMY", "우리 야전군" },
            { "YOU ", "우리 왕국 " },
            { "CAMPAIGN CHECK", "캠페인 검사" },
            { "HIERARCHY", "세력 구조" },
            { "ISSUES", "문제" },
            { "MISMATCH", "불일치" },
            { "INVALID", "무효" },
            { "AI OVERLOAD", "AI 전쟁 과부하" },
            { "QUEUED WARS", "대기 중인 전쟁" },
            { "QUEUE SLOTS", "대기열 슬롯" },
            { "OLDEST", "최장 대기" },
            { "CAMPAIGN ARMIES", "야전군" },
            { "hierarchy unavailable", "세력 계층 정보 없음" },
            { "Territory ownership, capital, or connected-realm integrity failed.", "영토 소유권, 수도 또는 연결된 왕국 구조 검증에 실패했습니다." },
            { "AI nation simulation is unavailable.", "AI 국가 시뮬레이션을 사용할 수 없습니다." },
            { "AI nation entry ", "AI 국가 항목 " },
            { "AI nation state is invalid: ", "AI 국가 상태 오류: " },
            { "REALM STATUS", "왕국 현황" },
            { "YOUR FIELD FORCE", "우리 야전군 편성" },
            { "SELECTED ORDER", "선택한 전투 명령" },
            { "TERRITORY / ARMIES / FRONTIERS", "영토 · 군대 · 국경" },
            { "Click your army to select it. Click friendly land to march, or a hostile frontier to attack after declaring war. Use 1–4 to change the field command.", "야전군을 클릭해 선택하세요. 아군 영토를 클릭하면 이동하고, 선전포고 후 적 국경을 클릭하면 공격합니다. 1~4번 키로 야전군 명령을 바꿀 수 있습니다." },
            { "Gold border: your realm  •  City marker: settlement  •  Banner: field army  •  Colored border: faction frontier", "금색 테두리: 우리 왕국  •  도시 표식: 정착지  •  깃발: 야전군  •  색상 테두리: 세력 국경" },
            { "The campaign simulation continues while this screen is open.", "이 화면을 보고 있는 동안에도 캠페인은 계속 진행됩니다." },
            { "① 내정 탭에서 정착지를 선택하고 건물 개선을 예약하세요.  ② 세계지도에서 인접 영토를 점령하고 정착지를 건설하세요.  ③ 군사 탭에서 병력을 모집·이동하고, 외교 탭에서 전쟁과 평화를 결정하세요.  ④ 승리 목표를 달성해 대륙을 통일하세요.", "① 내정에서 정착지를 선택해 건물을 개선하세요.  ② 세계지도에서 인접 영토를 확보하고 정착지를 세우세요.  ③ 군사에서 병력을 모집·이동하고 외교에서 조약과 전쟁을 결정하세요.  ④ 승리 조건을 달성해 대륙을 통일하세요." },
            { "Campaign world is unavailable.", "캠페인 세계를 불러올 수 없습니다." },
            { "SELECTED LAND", "선택한 영토" },
            { "Castle: capital  •  House: settlement  •  Banner: field army  •  Colored frontier: faction border", "성: 수도  •  가옥: 정착지  •  깃발: 야전군  •  색상 경계: 세력 국경" },
            { "Spearmen ", "창병 " },
            { "   Archers ", "   궁병 " },
            { "   Cavalry ", "   기병 " },
            { "Rams ", "공성추 " },
            { "   Catapults ", "   투석기 " },
            { "REALM ROSTER", "왕국 세력 현황" },
            { "LIVE TERRITORY", "실시간 영토" },
            { "OWNED ", "보유 " },
            { "FACTION", "세력" },
            { "RANK", "작위" },
            { "POLITICAL STATUS", "정치 상태" },
            { "INDEPENDENT", "독립 세력" },
            { "ELIMINATED", "멸망" },
            { "VASSAL OF ", "종주국: " },
            { "LAND", "영토" },
            { "SITES", "정착지" },
            { "CAP", "수도" },
            { "LAND = owned map tiles  /  SITES = placed settlements  /  CAP = capital sites", "영토 = 보유 지도 타일  /  정착지 = 건설된 정착지  /  수도 = 수도 정착지" },
            { "TREASURY & PRODUCTION", "국고 및 생산" },
            { "SELECTED SETTLEMENT", "선택한 정착지" },
            { "Select one of your settlement tiles on the map, then queue a facility. All facilities cost resources and use their configured campaign work hours.", "지도에서 우리 정착지를 선택한 뒤 시설 건설을 예약하세요. 시설 레벨별 설정된 캠페인 시간이 지나면 완공됩니다." },
            { "SETTLEMENT WORKS", "정착지 건설" },
            { "Found a permanent settlement on an unbuilt tile in your connected realm. Cost: W60 / S30 / G40.", "연결된 왕국의 미건설 영토에 정착지를 세웁니다. 비용: 목재 60 / 석재 30 / 금화 40." },
            { "Found Settlement", "정착지 건설" },
            { "DEVELOPMENT", "시설 개발" },
            { "Farm", "농장" },
            { "Lumber", "벌목장" },
            { "Quarry", "채석장" },
            { "Mine", "광산" },
            { "Market", "시장" },
            { "Orders enter the same settlement construction queue used by AI factions. Production begins after completion.", "건설 명령은 AI 세력과 동일한 정착지 대기열에 등록됩니다. 생산은 완공 후 시작됩니다." },
            { "CAMPAIGN SAVE", "캠페인 저장" },
            { "Save World", "세계 저장" },
            { "Load World", "세계 불러오기" },
            { "Campaign saved to this device.", "이 기기에 캠페인을 저장했습니다." },
            { "Save failed. The previous campaign file was preserved.", "저장에 실패했습니다. 이전 캠페인 파일은 보존되었습니다." },
            { "Saved world loaded.", "저장된 세계를 불러왔습니다." },
            { "No valid saved world found.", "유효한 저장 파일을 찾지 못했습니다." },
            { "CANCEL", "취소" },
            { "WORLD", "세계" },
            { "PAUSED", "일시정지" },
            { "SPACE  PAUSE   /   F5  QUICK SAVE", "스페이스: 일시정지  /  F5: 빠른 저장" }
        };

        private static readonly Dictionary<string, string> KoreanExactText = BuildKoreanExactText();

        private static Dictionary<string, string> BuildKoreanExactText()
        {
            var lookup = new Dictionary<string, string>(System.StringComparer.Ordinal);
            for (int i = 0; i < KoreanTextPairs.GetLength(0); i++)
                if (!lookup.ContainsKey(KoreanTextPairs[i, 0]))
                    lookup.Add(KoreanTextPairs[i, 0], KoreanTextPairs[i, 1]);
            return lookup;
        }

        private WorldPrototypeBootstrap world;
        private PrototypeScreenRouter screenRouter;
        private PrototypeGameSession gameSession;
        private GUIStyle panelStyle;
        private GUIStyle titleStyle;
        private GUIStyle bodyStyle;
        private GUIStyle buttonStyle;
        private GUIStyle resourceStyle;
        private GUIStyle campaignControlStyle;
        private GUIStyle diagnosticsStyle;
        private bool showDiagnostics;
        private bool showChronicle;
        private bool confirmNewCampaign;
        private float selectedCampaignSpeed = 1f;
        private readonly List<string> reconstructableFactions = new List<string>();
        private int reconstructionSelectionIndex;
        private float nextReconstructionRefreshTime;
        private string feedback = "내정 화면에서 우리 정착지를 선택하면 건물을 관리할 수 있습니다.";
        private int selectedFacilityIndex = -1;

        private void Awake()
        {
            world = GetComponent<WorldPrototypeBootstrap>();
            gameSession = GetComponent<PrototypeGameSession>();
            screenRouter = gameSession != null ? gameSession.Screens : GetComponent<PrototypeScreenRouter>();
        }

        private void Update()
        {
            if (world == null || !world.IsCampaignRunning()) return;

            if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1))
                SetCampaignSpeed(1f);
            else if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2))
                SetCampaignSpeed(2f);
            else if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3))
                SetCampaignSpeed(3f);

            if (Input.GetKeyDown(KeyCode.Space))
                Time.timeScale = Time.timeScale > 0f ? 0f : selectedCampaignSpeed;
        }

        private void SetCampaignSpeed(float speed)
        {
            selectedCampaignSpeed = Mathf.Clamp(speed, 1f, 3f);
            Time.timeScale = selectedCampaignSpeed;
        }

        private void EnsureStyles()
        {
            // OnGUI can be invoked during editor skin/domain transitions. Rebuild
            // each style independently instead of treating one style as proof
            // that the entire style set is valid.
            if (GUI.skin == null) return;

            if (koreanUiFont == null)
                koreanUiFont = Font.CreateDynamicFontFromOSFont(
                    new[] { "Malgun Gothic", "맑은 고딕", "Arial" }, 14);

            if (panelStyle == null)
                panelStyle = new GUIStyle(GUI.skin.box ?? new GUIStyle())
                {
                    alignment = TextAnchor.UpperLeft,
                    padding = new RectOffset(14, 14, 10, 10),
                    fontSize = 13
                };
            if (titleStyle == null)
                titleStyle = new GUIStyle(GUI.skin.label ?? new GUIStyle())
                {
                    fontSize = 17,
                    fontStyle = FontStyle.Bold,
                    normal = { textColor = new Color(0.94f, 0.84f, 0.61f) }
                };
            if (bodyStyle == null)
                bodyStyle = new GUIStyle(GUI.skin.label ?? new GUIStyle())
                {
                    fontSize = 12,
                    wordWrap = true,
                    normal = { textColor = new Color(0.88f, 0.87f, 0.79f) }
                };
            if (resourceStyle == null)
                resourceStyle = new GUIStyle(GUI.skin.label ?? new GUIStyle())
                {
                    fontSize = 13,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter,
                    normal = { textColor = new Color(0.93f, 0.90f, 0.78f) }
                };
            if (buttonStyle == null)
                buttonStyle = new GUIStyle(GUI.skin.button ?? new GUIStyle())
                {
                    fontSize = 12,
                    fontStyle = FontStyle.Bold,
                    wordWrap = true,
                    fixedHeight = 48
                };
            if (campaignControlStyle == null)
                campaignControlStyle = new GUIStyle(GUI.skin.button ?? new GUIStyle())
                {
                    fontSize = 10,
                    fontStyle = FontStyle.Bold,
                    wordWrap = true,
                    fixedHeight = 30,
                    padding = new RectOffset(2, 2, 2, 2)
                };
            if (diagnosticsStyle == null)
                diagnosticsStyle = new GUIStyle(GUI.skin.label ?? new GUIStyle())
                {
                    fontSize = 12,
                    wordWrap = true,
                    alignment = TextAnchor.UpperLeft,
                    normal = { textColor = new Color(0.88f, 0.9f, 0.82f) }
                };

            if (koreanUiFont != null)
            {
                panelStyle.font = koreanUiFont;
                titleStyle.font = koreanUiFont;
                bodyStyle.font = koreanUiFont;
                resourceStyle.font = koreanUiFont;
                buttonStyle.font = koreanUiFont;
                campaignControlStyle.font = koreanUiFont;
                diagnosticsStyle.font = koreanUiFont;
            }
        }

        public static string FormatCampaignResourceCost(int wood, int stone, int iron, int food, int gold)
        {
            var parts = new List<string>(5);
            if (wood > 0) parts.Add("목재 " + wood);
            if (stone > 0) parts.Add("석재 " + stone);
            if (iron > 0) parts.Add("철 " + iron);
            if (food > 0) parts.Add("식량 " + food);
            if (gold > 0) parts.Add("금화 " + gold);
            return parts.Count == 0 ? "무료" : string.Join(" · ", parts.ToArray());
        }

        public static string GetResourceShortageSummary(Eldoria.PrototypeResourceBundle cost,
            int wood, int stone, int iron, int food, int gold)
        {
            if (cost == null) return "비용 정보를 확인할 수 없습니다.";
            var shortages = new System.Collections.Generic.List<string>();
            if (wood < cost.wood) shortages.Add("목재 " + (cost.wood - wood) + " 부족");
            if (stone < cost.stone) shortages.Add("석재 " + (cost.stone - stone) + " 부족");
            if (iron < cost.iron) shortages.Add("철 " + (cost.iron - iron) + " 부족");
            if (food < cost.food) shortages.Add("식량 " + (cost.food - food) + " 부족");
            if (gold < cost.gold) shortages.Add("금화 " + (cost.gold - gold) + " 부족");
            return shortages.Count == 0 ? string.Empty : string.Join(" · ", shortages.ToArray());
        }

        public static string GetRecruitmentCostSummary(string unitType)
        {
            Eldoria.PrototypeResourceBundle cost;
            int amount;
            if (!Eldoria.PrototypeRecruitmentRules.TryGetTerms(unitType, out cost, out amount))
                return "알 수 없는 병종";
            string unitName;
            switch ((unitType ?? string.Empty).Trim().ToLowerInvariant())
            {
                case "spearmen": unitName = "창병"; break;
                case "archers": unitName = "궁병"; break;
                case "cavalry": unitName = "기병"; break;
                case "ram": unitName = "공성추"; break;
                case "catapult": unitName = "투석기"; break;
                default: unitName = unitType; break;
            }
            return unitName + " " + amount + "명 모집 · 비용: " +
                FormatCampaignResourceCost(cost.wood, cost.stone, cost.iron, cost.food, cost.gold);
        }

        public static string GetSettlementFoundationCostSummary()
        {
            return "정착지 건설 총비용: " + FormatCampaignResourceCost(
                Eldoria.PrototypeCampaignCommandExecutor.SettlementProjectWoodCost * 2,
                Eldoria.PrototypeCampaignCommandExecutor.SettlementProjectStoneCost * 2,
                0, 0,
                Eldoria.PrototypeCampaignCommandExecutor.SettlementProjectGoldCost * 2);
        }

        public static string GetFrontierClaimCostSummary()
        {
            return FormatCampaignResourceCost(
                Eldoria.PrototypeCampaignCommandExecutor.FrontierClaimWoodCost, 0, 0,
                Eldoria.PrototypeCampaignCommandExecutor.FrontierClaimFoodCost,
                Eldoria.PrototypeCampaignCommandExecutor.FrontierClaimGoldCost);
        }

        public static string GetFacilityConstructionCostSummary(int facilityType)
        {
            Eldoria.PrototypeResourceBundle cost;
            int workHours;
            if (!Eldoria.PrototypeCampaignFacilityRules.TryGetTerms(facilityType, out cost, out workHours))
                return "건설 조건을 확인할 수 없습니다.";
            return FormatCampaignResourceCost(cost.wood, cost.stone, cost.iron, cost.food, cost.gold) +
                " · 작업 " + workHours + "시간";
        }

        public static string LocalizeUiText(string value)
        {
            if (string.IsNullOrEmpty(value)) return value;
            value = PrototypeUiText.Localize(value);
            string exact;
            if (KoreanExactText.TryGetValue(value, out exact)) return exact;
            string localized = value;
            for (int i = 0; i < KoreanTextPairs.GetLength(0); i++)
                localized = localized.Replace(KoreanTextPairs[i, 0], KoreanTextPairs[i, 1]);

            localized = localized.Replace("PLAYER", "우리 왕국");
            localized = Regex.Replace(localized, @"\bAI_(\d+)\b", "세력 $1");
            localized = Regex.Replace(localized, @"\bW(?=\d)", "목재 ");
            localized = Regex.Replace(localized, @"\bS(?=\d)", "석재 ");
            localized = Regex.Replace(localized, @"\bI(?=\d)", "철 ");
            localized = Regex.Replace(localized, @"\bF(?=\d)", "식량 ");
            localized = Regex.Replace(localized, @"\bG(?=\d)", "금화 ");
            localized = localized.Replace("Farm", "농장")
                .Replace("Lumberyard", "벌목장").Replace("Quarry", "채석장")
                .Replace("Mine", "광산").Replace("Market", "시장")
                .Replace("Pasture", "목장").Replace("Spearmen", "창병")
                .Replace("Archers", "궁병").Replace("Cavalry", "기병")
                .Replace("Catapult", "투석기").Replace("Ram", "공성추")
                .Replace("Unknown facility", "알 수 없는 건물")
                .Replace("Lv.", "레벨 ").Replace("/h", "/시간")
                .Replace("  |  ", "  ·  ").Replace("  /  ", "  ·  ");
            return localized;
        }

        private static void DrawLabel(Rect rect, string text, GUIStyle style)
        {
            GUI.Label(rect, LocalizeUiText(text), style);
        }

        private static bool DrawButton(Rect rect, string text, GUIStyle style)
        {
            return GUI.Button(rect, LocalizeUiText(text), style);
        }

        public bool IsPointerOverHud(Vector2 screenPosition)
        {
            PrototypeHudRects rects = PrototypeHudLayout.Current(showChronicle);
            // Input.mousePosition uses a bottom-left origin; IMGUI rectangles use top-left.
            Vector2 guiPosition = new Vector2(screenPosition.x, Screen.height - screenPosition.y) / rects.scale;
            return rects.topBar.Contains(guiPosition) ||
                (world != null && world.ShouldShowFirstFiveMinutesGuide &&
                    !firstFiveMinutesGuideDismissed && !confirmNewCampaign &&
                    rects.firstFiveMinutesGuide.Contains(guiPosition)) ||
                (PrototypeScreenPresentation.ShouldShowSettlementPanel(screenRouter) &&
                    rects.settlementPanel.Contains(guiPosition)) ||
                rects.leftPanel.Contains(guiPosition) ||
                (PrototypeScreenPresentation.ShouldShowRealmCommandPanel(screenRouter) &&
                    rects.commandPanel.Contains(guiPosition)) ||
                (showDiagnostics && rects.diagnosticsPanel.Contains(guiPosition)) ||
                (showChronicle && rects.chroniclePanel.Contains(guiPosition)) ||
                (confirmNewCampaign && new Rect(rects.width * 0.5f - 250f,
                    rects.height * 0.5f - 75f, 500f, 150f).Contains(guiPosition));
        }

        private void FocusDomesticSettlementCamera()
        {
            if (world == null) world = GetComponent<WorldPrototypeBootstrap>();
            if (world == null) return;
            Vector3 position;
            if (!world.TryGetDomesticFocusPosition(out position)) return;
            StrategyCameraController cameraController = FindFirstObjectByType<StrategyCameraController>();
            if (cameraController != null) cameraController.EnterDomesticView(position);
        }

        private void RestoreWorldMapCamera()
        {
            StrategyCameraController cameraController = FindFirstObjectByType<StrategyCameraController>();
            if (cameraController != null) cameraController.ExitDomesticView();
        }

        private void OnGUI()
        {
            if (world == null) world = GetComponent<WorldPrototypeBootstrap>();
            if (gameSession == null) gameSession = GetComponent<PrototypeGameSession>();
            if (screenRouter == null) screenRouter = gameSession != null ? gameSession.Screens : GetComponent<PrototypeScreenRouter>();
            if (world == null || GUI.skin == null) return;
            EnsureStyles();
            if (panelStyle == null || titleStyle == null || bodyStyle == null ||
                buttonStyle == null || resourceStyle == null ||
                campaignControlStyle == null || diagnosticsStyle == null)
                return;

            PrototypeHudRects rects = PrototypeHudLayout.Current(showChronicle);
            Matrix4x4 previous = GUI.matrix;
            int previousDepth = GUI.depth;
            // Keep this campaign HUD above other immediate-mode overlays. The domestic
            // settlement panel is drawn after the shared bars so its opaque box cannot
            // obscure the controls that the player needs to leave the screen.
            GUI.depth = -100;
            try
            {
                GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity,
                    new Vector3(rects.scale, rects.scale, 1f));
                float width = rects.width;
            float height = rects.height;

            GUI.Box(rects.topBar, GUIContent.none, panelStyle);
            if (showDiagnostics)
            {
                Rect diagnostics = rects.diagnosticsPanel;
                GUI.Box(diagnostics, GUIContent.none, panelStyle);
                DrawLabel(new Rect(diagnostics.x + 14f, diagnostics.y + 10f, diagnostics.width - 28f, 24f),
                    "CAMPAIGN INTEGRITY CHECK", titleStyle);
                DrawLabel(new Rect(diagnostics.x + 14f, diagnostics.y + 38f, diagnostics.width - 28f, 136f),
                    world.GetCampaignDiagnosticsSummary(), diagnosticsStyle);
            }
            // Travian-inspired resource strip: five readable stock/production cards.
            float controlLeft = width - 512f;
            string[] resourceCards = world.GetPrototypeResourceCardSummaries();
            float resourceAreaWidth = Mathf.Max(360f, controlLeft - 220f - 42f);
            float resourceGap = 5f;
            float resourceCardWidth = (resourceAreaWidth - resourceGap * 4f) / 5f;
            for (int resourceIndex = 0; resourceIndex < resourceCards.Length; resourceIndex++)
            {
                Rect resourceRect = new Rect(24f + resourceIndex * (resourceCardWidth + resourceGap),
                    16f, resourceCardWidth, 40f);
                GUI.Box(resourceRect, GUIContent.none, panelStyle);
                DrawLabel(new Rect(resourceRect.x + 3f, resourceRect.y + 2f,
                    resourceRect.width - 6f, resourceRect.height - 4f),
                    resourceCards[resourceIndex], resourceStyle);
            }
            if (screenRouter != null)
            {
                if (DrawButton(new Rect(controlLeft - 190f, 20f, 90f, 30f),
                    screenRouter.IsDomestic ? "DOMESTIC *" : "DOMESTIC", campaignControlStyle))
                {
                    screenRouter.ShowDomestic();
                    FocusDomesticSettlementCamera();
                }
                if (DrawButton(new Rect(controlLeft - 96f, 20f, 90f, 30f),
                    screenRouter.IsWorldMap ? "WORLD MAP *" : "WORLD MAP", campaignControlStyle))
                {
                    screenRouter.ShowWorldMap();
                    RestoreWorldMapCamera();
                }
            }
            if (DrawButton(new Rect(controlLeft, 20f, 54f, 30f), "SAVE", campaignControlStyle))
                feedback = world.SavePrototypeWorld() ? "Campaign saved." : "Save failed; see Console.";
            if (DrawButton(new Rect(controlLeft + 58f, 20f, 54f, 30f), "LOAD", campaignControlStyle))
            {
                bool loaded = world.LoadPrototypeWorld();
                feedback = loaded ? "Campaign loaded." : "Load failed; no valid save was restored.";
                if (loaded) Time.timeScale = world.IsCampaignRunning() ? selectedCampaignSpeed : 0f;
            }

            bool canPause = world.IsCampaignRunning();
            GUI.enabled = canPause;
            if (DrawButton(new Rect(controlLeft + 116f, 20f, 40f, 30f),
                Mathf.Approximately(selectedCampaignSpeed, 1f) ? "1X*" : "1X", campaignControlStyle))
            {
                SetCampaignSpeed(1f);
            }
            if (DrawButton(new Rect(controlLeft + 160f, 20f, 40f, 30f),
                Mathf.Approximately(selectedCampaignSpeed, 2f) ? "2X*" : "2X", campaignControlStyle))
            {
                SetCampaignSpeed(2f);
            }
            if (DrawButton(new Rect(controlLeft + 204f, 20f, 40f, 30f),
                Mathf.Approximately(selectedCampaignSpeed, 3f) ? "3X*" : "3X", campaignControlStyle))
            {
                SetCampaignSpeed(3f);
            }
            if (DrawButton(new Rect(controlLeft + 248f, 20f, 60f, 30f),
                Time.timeScale > 0f ? "PAUSE" : "RESUME", campaignControlStyle))
                Time.timeScale = Time.timeScale > 0f ? 0f : selectedCampaignSpeed;
            GUI.enabled = true;
            if (DrawButton(new Rect(controlLeft + 314f, 20f, 54f, 30f),
                showDiagnostics ? "CLOSE" : "CHECK", campaignControlStyle))
                showDiagnostics = !showDiagnostics;
            if (DrawButton(new Rect(controlLeft + 374f, 20f, 66f, 30f),
                showChronicle ? "HIDE LOG" : "CHRONICLE", campaignControlStyle))
                showChronicle = !showChronicle;
            if (DrawButton(new Rect(controlLeft + 446f, 20f, 54f, 30f), "NEW", campaignControlStyle))
                confirmNewCampaign = true;

            bool domesticScreen = PrototypeScreenPresentation.IsDomestic(screenRouter);
            if (domesticScreen)
            {
                float panelHeight = rects.settlementPanel.height;
                float panelWidth = rects.settlementPanel.width;
                float left = rects.settlementPanel.x;
                float top = rects.settlementPanel.y;
                GUI.Box(new Rect(left, top, panelWidth, panelHeight), GUIContent.none, panelStyle);
    
                DrawLabel(new Rect(left + 14, top + 8, panelWidth - 220, 24),
                    "VILLAGE OVERVIEW", titleStyle);
                DrawSettlementNavigation(left, top, panelWidth);
                DrawLabel(new Rect(left + 14, top + 34, panelWidth - 28, 60),
                    world.GetSelectedTerritorySummary() + "\n" +
                    world.GetSelectedSettlementEconomySummary() + "\n" +
                    world.GetPlayerSettlementPortfolioSummary(), bodyStyle);
    
                string owner = world.GetSelectedTerritoryFactionId();
                bool playerSettlement = owner == "PLAYER";
                float gap = 7f;
                float buttonWidth = (panelWidth - 28f - gap * 2f) / 3f;
                float buttonTop = top + 100f;
                for (int i = 0; i < FacilityNames.Length; i++)
                {
                    int level = world.GetSelectedFacilityLevel(i);
                    bool available = playerSettlement && level >= 0 && level < 5 &&
                        world.CanUpgradeSelectedSettlementFacility(i);
                    Eldoria.PrototypeResourceBundle cost;
                    bool hasTerms = Eldoria.PrototypeCampaignFacilityRules.TryGetTerms(i, out cost, out _);
                    int workHours = hasTerms
                        ? Eldoria.PrototypeCampaignFacilityRules.GetConstructionWorkHours(level >= 0 ? level + 1 : 1)
                        : 0;
                    string label = level < 0 ? FacilityNames[i] + "\n건물 없음" :
                        FacilityNames[i] + "  레벨 " + level + " · " +
                        world.GetSelectedFacilityProductionSummary(i) + "\n목" + (hasTerms ? cost.wood : 0) +
                        " 석" + (hasTerms ? cost.stone : 0) + " 철" + (hasTerms ? cost.iron : 0) +
                        " 금" + (hasTerms ? cost.gold : 0) + "  ·  작업 " + (hasTerms ? PrototypeCampaignFacilityRules.GetConstructionWorkHours(level >= 0 ? level + 1 : 1) : 0) + "시간";
                    int column = i % 3;
                    int row = i / 3;
                    bool selected = selectedFacilityIndex == i;
                    string selectionLabel = selected ? "SELECTED  |  " + label : label;
                    GUI.enabled = playerSettlement && level >= 0;
                    if (DrawButton(new Rect(left + 14f + column * (buttonWidth + gap),
                        buttonTop + row * 46f, buttonWidth, 42f), selectionLabel, buttonStyle))
                    {
                        selectedFacilityIndex = i;
                        world.SetSelectedFacilityForPresentation(i);
                        feedback = FacilityNames[i] + " 내정 슬롯을 선택했습니다.";
                    }
                    GUI.enabled = true;
                }
    
                int selectedLevel = world.GetSelectedFacilityLevel(selectedFacilityIndex);
                bool canUpgradeSelected = playerSettlement && selectedLevel >= 0 &&
                    selectedLevel < 5 && world.CanUpgradeSelectedSettlementFacility(selectedFacilityIndex);
                string selectedFacilityLabel = selectedFacilityIndex >= 0 &&
                    selectedFacilityIndex < FacilityNames.Length
                    ? FacilityNames[selectedFacilityIndex] + "  Lv." + Mathf.Max(0, selectedLevel) +
                        " · " + world.GetSelectedFacilityConstructionStatus(selectedFacilityIndex)
                    : "자원 슬롯을 선택해 레벨과 건설 상태를 확인하세요.";
                DrawLabel(new Rect(left + 14f, buttonTop + 91f, panelWidth - 270f, 30f),
                    "선택한 자원 시설  " + selectedFacilityLabel, bodyStyle);
                GUI.enabled = canUpgradeSelected;
                if (DrawButton(new Rect(left + panelWidth - 242f, buttonTop + 91f, 228f, 30f),
                    "QUEUE UPGRADE", campaignControlStyle))
                {
                    bool upgraded = world.TryUpgradeSelectedSettlementFacility(selectedFacilityIndex);
                    feedback = upgraded ? FacilityNames[selectedFacilityIndex] +
                        " construction queued." : "Construction order failed: check resources and queue capacity.";
                }
                GUI.enabled = true;

                int displayedConstructionHours = selectedLevel >= 0
                    ? PrototypeCampaignFacilityRules.GetConstructionWorkHours(selectedLevel + 1)
                    : PrototypeCampaignFacilityRules.GetConstructionWorkHours(1);
                string stateHint = !playerSettlement ? "우리 소유 정착지를 선택하세요." :
                    world.GetSelectedFacilityLevel(0) < 0 ? "이 지역에는 정착지가 없습니다." :
                    "다음 시설 개선은 " + displayedConstructionHours +
                    " 캠페인 시간이 걸립니다. 생산은 완공 후 시작됩니다.";
                float defenseTop = buttonTop + 128f;
                int wallLevel = world.GetSelectedWallLevel();
                int worksLevel = world.GetSelectedDefensiveBuildingLevel();
                bool canWall = playerSettlement && wallLevel >= 0 && wallLevel < 10 &&
                    world.CanUpgradeSelectedDefense(true);
                bool canWorks = playerSettlement && worksLevel >= 0 && worksLevel < 10 &&
                    world.CanUpgradeSelectedDefense(false);
                PrototypeResourceBundle wallCost;
                PrototypeResourceBundle worksCost;
                bool hasWallTerms = PrototypeCampaignFacilityRules.TryGetDefenseUpgradeTerms(
                    true, wallLevel, out wallCost);
                bool hasWorksTerms = PrototypeCampaignFacilityRules.TryGetDefenseUpgradeTerms(
                    false, worksLevel, out worksCost);
                GUI.enabled = canWall;
                if (DrawButton(new Rect(left + 14f, defenseTop, 220f, 48f),
                    "성벽 강화  레벨 " + Mathf.Max(0, wallLevel) + "\n목" +
                    (hasWallTerms ? wallCost.wood : 0) + " 석" + (hasWallTerms ? wallCost.stone : 0) +
                    " 철" + (hasWallTerms ? wallCost.iron : 0) + " 금" + (hasWallTerms ? wallCost.gold : 0),
                    buttonStyle))
                {
                    bool upgraded = world.TryUpgradeSelectedDefense(true);
                    feedback = upgraded ? "Settlement walls fortified." : "Wall upgrade failed.";
                }
                GUI.enabled = canWorks;
                if (DrawButton(new Rect(left + 242f, defenseTop, 220f, 48f),
                    "방어 시설  레벨 " + Mathf.Max(0, worksLevel) + "\n목" +
                    (hasWorksTerms ? worksCost.wood : 0) + " 석" + (hasWorksTerms ? worksCost.stone : 0) +
                    " 철" + (hasWorksTerms ? worksCost.iron : 0) + " 금" + (hasWorksTerms ? worksCost.gold : 0),
                    buttonStyle))
                {
                    bool upgraded = world.TryUpgradeSelectedDefense(false);
                    feedback = upgraded ? "Defensive works improved." : "Defensive upgrade failed.";
                }
                GUI.enabled = true;
                DrawLabel(new Rect(left + 475f, defenseTop + 2f, panelWidth - 490f, 44f),
                    "Walls increase garrison protection. Defensive works improve the settlement's military infrastructure.",
                    bodyStyle);
                float garrisonTop = defenseTop + 55f;
                int spearmen = world.GetSelectedSettlementGarrisonSpearmen();
                int archers = world.GetSelectedSettlementGarrisonArchers();
                int capacity = world.GetSelectedSettlementGarrisonCapacity();
                DrawLabel(new Rect(left + 14f, garrisonTop, 250f, 30f),
                    "주둔군  창병 " + Mathf.Max(0, spearmen) + "  궁병 " + Mathf.Max(0, archers) +
                    " / " + capacity + "  |  유지비 " + (Mathf.Max(0, spearmen) + Mathf.Max(0, archers)) + "/시간", bodyStyle);
                GUI.enabled = spearmen >= 0 && world.CanRecruitSelectedGarrison(false);
                if (DrawButton(new Rect(left + 270f, garrisonTop, 180f, 34f), "Recruit Spearmen +" + world.GetSelectedGarrisonRecruitmentAmount(false), buttonStyle))
                {
                    int recruited;
                    feedback = world.TryRecruitSelectedGarrison(false, out recruited)
                        ? recruited + " spearmen recruited." : "Recruitment unavailable.";
                }
                GUI.enabled = archers >= 0 && world.CanRecruitSelectedGarrison(true);
                if (DrawButton(new Rect(left + 458f, garrisonTop, 180f, 34f), "Recruit Archers +" + world.GetSelectedGarrisonRecruitmentAmount(true), buttonStyle))
                {
                    int recruited;
                    feedback = world.TryRecruitSelectedGarrison(true, out recruited)
                        ? recruited + " archers recruited." : "Recruitment unavailable.";
                }
                GUI.enabled = true;
                float queueTop = garrisonTop + 38f;
                DrawLabel(new Rect(left + 14f, queueTop, panelWidth - 28f, 50f),
                    world.GetSelectedConstructionQueueSummary(), bodyStyle);
                string transactionReceipt = gameSession == null
                    ? string.Empty : gameSession.LastResourceTransactionSummary;
                string commandStatus = feedback + (string.IsNullOrEmpty(transactionReceipt)
                    ? string.Empty : "  |  " + transactionReceipt);
                DrawLabel(new Rect(left + 14f, queueTop + 50f, panelWidth - 28f, 34f),
                    commandStatus + "  " + stateHint, bodyStyle);
                DrawLabel(new Rect(left + 14, top + panelHeight - 23f, panelWidth - 28, 18),
                    "지도: 금색 테두리 = 우리 세력  |  도시 표식 = 정착지. 자원 시설은 내정 화면에서 관리합니다.",
                    bodyStyle);
    
    
            }
            rects = PrototypeHudLayout.Current(showChronicle);
            if (PrototypeScreenPresentation.ShouldShowRealmCommandPanel(screenRouter))
                DrawCampaignCommandPanel(rects.commandPanel);
            if (showChronicle) DrawCampaignChroniclePanel(rects.chroniclePanel);
            if (confirmNewCampaign) DrawNewCampaignConfirmation(width, height);
            if (world.ShouldShowFirstFiveMinutesGuide && !firstFiveMinutesGuideDismissed &&
                !confirmNewCampaign)
                DrawFirstFiveMinutesGuide(rects);
            if (!world.IsCampaignRunning())
            {
                const float resultWidth = 520f;
                const float resultHeight = 116f;
                float resultLeft = (width - resultWidth) * 0.5f;
                float resultTop = (height - resultHeight) * 0.5f;
                GUI.Box(new Rect(resultLeft, resultTop, resultWidth, resultHeight),
                    GUIContent.none, panelStyle);
                DrawLabel(new Rect(resultLeft + 18f, resultTop + 12f,
                    resultWidth - 36f, 28f), "CAMPAIGN CONCLUDED", titleStyle);
                DrawLabel(new Rect(resultLeft + 18f, resultTop + 44f,
                    resultWidth - 36f, 58f), world.GetCampaignEndgameSummary(), bodyStyle);
            }
            }
            finally
            {
                GUI.matrix = previous;
                GUI.depth = previousDepth;
            }
        }

        private void DrawNewCampaignConfirmation(float width, float height)
        {
            const float modalWidth = 500f;
            const float modalHeight = 150f;
            float left = (width - modalWidth) * 0.5f;
            float top = (height - modalHeight) * 0.5f;
            GUI.Box(new Rect(left, top, modalWidth, modalHeight), GUIContent.none, panelStyle);
            DrawLabel(new Rect(left + 18f, top + 14f, modalWidth - 36f, 28f),
                "START A NEW CAMPAIGN?", titleStyle);
            DrawLabel(new Rect(left + 18f, top + 46f, modalWidth - 36f, 38f),
                "The current campaign in memory will be replaced. A new campaign save will be created.", bodyStyle);
            if (DrawButton(new Rect(left + 18f, top + 98f, 220f, 36f), "CANCEL", campaignControlStyle))
                confirmNewCampaign = false;
            if (DrawButton(new Rect(left + 260f, top + 98f, 222f, 36f), "CONFIRM NEW CAMPAIGN", campaignControlStyle))
            {
                confirmNewCampaign = false;
                world.Generate();
                world.SetFirstFiveMinutesGuideVisible(true);
                firstFiveMinutesGuideDismissed = false;
                Time.timeScale = selectedCampaignSpeed;
                feedback = world.SavePrototypeWorld()
                    ? "New campaign started and saved."
                    : "New campaign started, but saving failed; check Console before closing the game.";
            }
        }

        private void DrawCampaignChroniclePanel(Rect rect)
        {
            float panelWidth = rect.width;
            float left = rect.x;
            float top = rect.y;
            float panelHeight = rect.height;
            GUI.Box(new Rect(left, top, panelWidth, panelHeight), GUIContent.none, panelStyle);
            DrawLabel(new Rect(left + 12f, top + 8f, panelWidth - 24f, 24f),
                "CAMPAIGN CHRONICLE", titleStyle);

            IReadOnlyList<string> events = world.GetCampaignChronicle();
            if (events == null || events.Count == 0)
            {
                DrawLabel(new Rect(left + 12f, top + 38f, panelWidth - 24f, 22f),
                    "No campaign events recorded yet.", bodyStyle);
                return;
            }

            int visibleCount = Mathf.Min(events.Count,
                Mathf.Max(1, (int)((panelHeight - 40f) / 22f)));
            for (int i = 0; i < visibleCount; i++)
            {
                string entry = events[i] ?? string.Empty;
                DrawLabel(new Rect(left + 12f, top + 34f + i * 22f,
                    panelWidth - 24f, 21f), entry, bodyStyle);
            }
        }

        private static string GetPlayerRealmVassalSummary(
            PrototypeFactionHierarchy hierarchy, PrototypeFaction player, PrototypeFaction selected)
        {
            if (hierarchy == null || player == null) return "VASSALS  Political roster unavailable.";

            if (!string.IsNullOrEmpty(player.overlordId))
            {
                string policy = player.vassalTerms == null ? "UNKNOWN" :
                    player.vassalTerms.policy == PrototypeTributePolicy.Generous ? "GENEROUS 10%" :
                    player.vassalTerms.policy == PrototypeTributePolicy.Harsh ? "HARSH 35%" : "STANDARD 20%";
                int loyalty = hierarchy.GetVassalLoyalty("PLAYER");
                string state = GetVassalStateLabel(100 - loyalty);
                return "YOUR OVERLORD  " + player.overlordId + "  |  LOYALTY " + loyalty +
                    "  |  " + state + "  |  " + policy;
            }

            PrototypeRealmPoliticalSummary summary = hierarchy.GetRealmPoliticalSummary("PLAYER");
            string overview = "VASSALS " + summary.directVassalCount +
                "  |  AVG LOYALTY " + summary.averageVassalLoyalty +
                "  |  L" + summary.loyalVassalCount +
                " R" + summary.restlessVassalCount +
                " D" + summary.disloyalVassalCount +
                " B" + summary.rebelliousVassalCount;
            if (selected == null || selected.overlordId != "PLAYER" || selected.vassalTerms == null)
                return overview;

            int selectedLoyalty = hierarchy.GetVassalLoyalty(selected.factionId);
            string selectedPolicy = selected.vassalTerms.policy == PrototypeTributePolicy.Generous
                ? "GENEROUS 10%" : selected.vassalTerms.policy == PrototypeTributePolicy.Harsh
                    ? "HARSH 35%" : "STANDARD 20%";
            return overview + "\nTARGET " + selected.factionId + "  |  LOYALTY " +
                selectedLoyalty + "  |  " + GetVassalStateLabel(100 - selectedLoyalty) +
                "  |  " + selectedPolicy;
        }

        private static string GetVassalStateLabel(int discontent)
        {
            switch (PrototypeVassalRules.GetVassalState(discontent))
            {
                case PrototypeVassalState.Restless: return "RESTLESS";
                case PrototypeVassalState.Disloyal: return "DISLOYAL";
                case PrototypeVassalState.Rebellion: return "REBELLION";
                default: return "LOYAL";
            }
        }

        private void DrawCampaignCommandPanel(Rect rect)
        {
            float panelWidth = rect.width;
            float left = rect.x;
            float top = rect.y;
            float panelHeight = rect.height;
            GUI.Box(new Rect(left, top, panelWidth, panelHeight), GUIContent.none, panelStyle);
            DrawLabel(new Rect(left + 12f, top + 8f, panelWidth - 24f, 24f),
                "REALM COMMAND", titleStyle);

            string targetId = world.GetSelectedTerritoryFactionId();
            PrototypeFactionHierarchy hierarchy = world.GetFactionHierarchy();
            PrototypeFaction target = hierarchy == null ? null : hierarchy.Find(targetId);
            PrototypeFaction player = hierarchy == null ? null : hierarchy.Find("PLAYER");
            bool targetIsForeign = target != null && !target.isEliminated &&
                target.factionId != "PLAYER" && !world.IsPlayerRealmFaction(target.factionId) &&
                target.IsIndependent;
            bool atWar = targetIsForeign && world.IsPlayerAtWarWith(targetId);
            bool directVassal = target != null && target.overlordId == "PLAYER";
            DrawLabel(new Rect(left + 12f, top + 34f, panelWidth - 24f, 42f),
                "TARGET  " + (string.IsNullOrEmpty(targetId) ? "Select a territory" : targetId) +
                (target == null ? string.Empty : "  /  " + target.rank +
                    (target.isEliminated ? "  /  FALLEN" : string.Empty)) +
                "\nRELATION  " + (target == null ? "—" :
                    world.IsPlayerRealmFaction(targetId) ? "Your realm" :
                    atWar ? "AT WAR" : "Independent / Foreign"),
                bodyStyle);

            DrawLabel(new Rect(left + 12f, top + 78f, panelWidth - 24f, 58f),
                "REALM WAR  " + world.GetPlayerWarSummary() +
                "\nFRONT QUEUE  " + world.GetFactionWarQueueSummary("PLAYER") +
                "\n" + GetPlayerRealmVassalSummary(hierarchy, player, target),
                bodyStyle);
            DrawLabel(new Rect(left + 12f, top + 138f, panelWidth - 24f, 42f),
                world.GetSelectedFrontlineSummary(), bodyStyle);

            float gap = 6f;
            float buttonWidth = (panelWidth - 30f - gap) * 0.5f;
            float x1 = left + 12f;
            float x2 = x1 + buttonWidth + gap;
            float y = top + 184f;
            GUI.enabled = world.IsCampaignRunning() && targetIsForeign;
            if (DrawButton(new Rect(x1, y, buttonWidth, 32f),
                atWar ? "BORDER PEACE" : "DECLARE WAR", campaignControlStyle))
            {
                string reason;
                bool ok = atWar
                    ? world.TryPlayerMakePeaceWithBorderTransfer(targetId, out reason)
                    : world.TryPlayerDeclareWar(targetId, out reason);
                feedback = ok
                    ? (atWar ? "Border peace concluded with " : "War declared against ") + targetId + "."
                    : reason;
            }
            GUI.enabled = world.IsCampaignRunning() && atWar;
            if (DrawButton(new Rect(x2, y, buttonWidth, 32f), "OFFER PEACE", campaignControlStyle))
            {
                string reason;
                bool ok = world.TryPlayerMakePeace(targetId, out reason);
                feedback = ok ? "Peace concluded with " + targetId + "." : reason;
            }

            y += 38f;
            GUI.enabled = world.IsCampaignRunning() && targetIsForeign && !atWar &&
                world.GetPlayerAdjacentFactionIds().Contains(targetId);
            if (DrawButton(new Rect(x1, y, buttonWidth, 32f), "OFFER VASSALAGE", campaignControlStyle))
            {
                string reason;
                bool ok = world.TryPlayerOfferVassalage(targetId, out reason);
                feedback = ok ? "Vassalage accepted: " + targetId + "." : reason;
            }
            GUI.enabled = world.IsCampaignRunning() && directVassal;
            if (DrawButton(new Rect(x2, y, buttonWidth, 32f), "RELEASE VASSAL", campaignControlStyle))
            {
                string reason;
                bool ok = world.TryPlayerReleaseVassal(targetId, out reason);
                feedback = ok ? targetId + " released." : reason;
            }

            y += 38f;
            bool playerIsVassal = player != null && !string.IsNullOrEmpty(player.overlordId);
            GUI.enabled = world.IsCampaignRunning() &&
                (playerIsVassal || (targetIsForeign && !atWar));
            if (DrawButton(new Rect(x1, y, buttonWidth, 32f),
                playerIsVassal ? "DECLARE INDEPENDENCE" : "NON-AGGRESSION", campaignControlStyle))
            {
                string reason;
                bool ok = playerIsVassal
                    ? world.TryPlayerDeclareIndependence(out reason)
                    : world.TryPlayerOfferTreaty(targetId, PrototypeTreatyType.NonAggression, out reason);
                feedback = ok ? (playerIsVassal ? "Independence declared." :
                    "Non-aggression treaty: " + targetId + ".") : reason;
            }
            GUI.enabled = world.IsCampaignRunning() && targetIsForeign && !atWar;
            if (DrawButton(new Rect(x2, y, buttonWidth, 32f), "TRADE PACT", campaignControlStyle))
            {
                string reason;
                bool ok = world.TryPlayerOfferTreaty(targetId, PrototypeTreatyType.TradePact, out reason);
                feedback = ok ? "Trade pact: " + targetId + "." : reason;
            }
            GUI.enabled = true;

            y += 40f;
            DrawLabel(new Rect(x1, y, panelWidth - 24f, 34f),
                "AI ARMIES  " + world.GetCampaignArmySummary(), bodyStyle);
            y += 34f;
            string[] unitTypes = { "spearmen", "archers", "cavalry", "ram", "catapult" };
            string[] unitLabels = { "SPEARMEN +5", "ARCHERS +5", "CAVALRY +2", "RAM +1", "CATAPULT +1" };
            for (int i = 0; i < unitTypes.Length; i++)
            {
                int column = i % 2;
                int row = i / 2;
                GUI.enabled = world.IsCampaignRunning();
                if (DrawButton(new Rect(column == 0 ? x1 : x2, y + row * 34f,
                    buttonWidth, 30f), unitLabels[i], campaignControlStyle))
                {
                    string reason;
                    bool ok = world.TryRecruitPlayerUnit(unitTypes[i], out reason);
                    feedback = reason;
                }
            }
            GUI.enabled = true;

            y += 104f; // three 34px unit-button rows; the old 94px step overlapped the last row
            GUI.enabled = world.IsCampaignRunning();
            if (DrawButton(new Rect(x1, y, buttonWidth, 30f), "CLAIM FRONTIER", campaignControlStyle))
                feedback = world.TryPlayerClaimAdjacent() ? "Frontier tile claimed." :
                    "Claim failed: requires connected land and W10 F5 G5.";
            if (DrawButton(new Rect(x2, y, buttonWidth, 30f), "FOUND SETTLEMENT", campaignControlStyle))
            {
                string reason;
                bool ok = world.TryEstablishPlayerSettlement(out reason);
                feedback = reason;
            }
            y += 34f;
            GUI.enabled = world.IsCampaignRunning() && world.IsPlayerRealmFaction(targetId);
            if (DrawButton(new Rect(x1, y, panelWidth - 24f, 30f), "MOVE FIELD ARMY TO SELECTED TILE", campaignControlStyle))
            {
                string reason;
                bool ok = world.TryMovePlayerArmyToSelectedTile(out reason);
                feedback = ok ? "Field army movement order issued." : reason;
            }
            GUI.enabled = true;

            if (Time.unscaledTime >= nextReconstructionRefreshTime)
            {
                reconstructableFactions.Clear();
                reconstructableFactions.AddRange(world.GetReconstructableFactionIds());
                nextReconstructionRefreshTime = Time.unscaledTime + 1f;
                if (reconstructionSelectionIndex >= reconstructableFactions.Count)
                    reconstructionSelectionIndex = Mathf.Max(0, reconstructableFactions.Count - 1);
            }
            // Follow the move button (it used to sit at a fixed offset on top of it) and
            // skip the block instead of drawing outside the panel when space runs out.
            float legacyLabelTop = y + 36f;
            if (legacyLabelTop + 56f > top + panelHeight - 6f) return;
            if (reconstructableFactions.Count > 0)
            {
                string legacyId = reconstructableFactions[reconstructionSelectionIndex];
                DrawLabel(new Rect(x1, legacyLabelTop, panelWidth - 24f, 22f),
                    "HISTORIC LEGACY  /  " + legacyId, bodyStyle);
                float legacyButtonTop = legacyLabelTop + 24f;
                GUI.enabled = reconstructableFactions.Count > 1;
                if (DrawButton(new Rect(x1, legacyButtonTop, 42f, 30f), "<", campaignControlStyle))
                    reconstructionSelectionIndex = (reconstructionSelectionIndex +
                        reconstructableFactions.Count - 1) % reconstructableFactions.Count;
                if (DrawButton(new Rect(x1 + 46f, legacyButtonTop, 42f, 30f), ">", campaignControlStyle))
                    reconstructionSelectionIndex = (reconstructionSelectionIndex + 1) %
                        reconstructableFactions.Count;
                GUI.enabled = world.IsCampaignRunning();
                if (DrawButton(new Rect(x1 + 94f, legacyButtonTop, panelWidth - 118f, 30f),
                    "RECONSTRUCT FALLEN REALM", campaignControlStyle))
                {
                    string reason;
                    bool ok = world.TryReconstructFaction(legacyId, out reason);
                    feedback = reason;
                    nextReconstructionRefreshTime = 0f;
                }
                GUI.enabled = true;
            }
            else
            {
                DrawLabel(new Rect(x1, legacyLabelTop, panelWidth - 24f, 42f),
                    "HISTORIC LEGACY  /  No fallen realm currently has a valid neutral enclave.",
                    bodyStyle);
            }
        }
    }
}