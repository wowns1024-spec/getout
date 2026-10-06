using UnityEditor;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;

namespace GetOut.UI.Editor
{
    /// <summary>최초 로비 번역 표를 생성한다. 이미 편집한 문구와 키 ID는 보존한다.</summary>
    public static class LobbyLocalizationSetup
    {
        public static void Prepare()
        {
            const string root = "Assets/UI/Resources/UI/";
            var shared = AssetDatabase.LoadAssetAtPath<SharedTableData>(root + "LobbyShared.asset");
            if (shared == null)
            {
                shared = ScriptableObject.CreateInstance<SharedTableData>();
                shared.TableCollectionName = "Lobby";
                AssetDatabase.CreateAsset(shared, root + "LobbyShared.asset");
            }
            string[,] entries =
            {
                { "lobby.language-selector", "언어  한국어  ▼", "Language  English  ▼" },
                { "lobby.preferred-role", "현재 희망 역할\n{0}", "Preferred role\n{0}" },
                { "lobby.host-name", "방장  ·  {0}", "Room Host  ·  {0}" },
                { "lobby.self-name", "{0} (나)", "{0} (You)" },
                { "lobby.preview-ready", "{0} 희망\n준비", "{0}\nReady" },
                { "lobby.preview-waiting", "{0} 희망\n대기", "{0}\nWaiting" },
                { "lobby.host-prefix", "방장  ·  ", "Host  ·  " },
                { "lobby.random-prefix", "무작위  ·  ", "Random  ·  " },
                { "lobby.preference-status", "{0} 희망", "Pref: {0}" },
                { "lobby.player-status", "{0}\n{1}{2}{3}", "{0}\n{1}{2}{3}" },
                { "lobby.ready", "준비", "Ready" },
                { "lobby.waiting", "대기", "Waiting" },
                { "lobby.trap-selected", "{0} 선택!", "{0} selected!" },
                { "lobby.owned-count", "보유 {0} / {1}", "Owned {0} / {1}" },
                { "lobby.homeowner", "집주인", "Homeowner" },
                { "lobby.thief", "도둑", "Thief" },
                { "lobby.unassigned", "미정", "Unassigned" },
                { "lobby.preferred-role-change", "희망 역할 변경", "Preferred role change" },
                { "lobby.unready", "준비 해제", "Unready" },
                { "lobby.start-match", "경기 시작", "Start match" },
                { "lobby.leave-lobby", "로비 나가기", "Leave lobby" },
                { "lobby.request", "요청", "Request" },
                { "lobby.you-are-not-currently-in-the-lobby", "현재 로비에 참가한 상태가 아닙니다.", "You are not currently in the lobby." },
                { "lobby.this-is-unavailable-during-the-current-lobby-phase", "현재 로비 단계에서는 수행할 수 없습니다.", "This is unavailable during the current lobby phase." },
                { "lobby.you-are-already-ready", "이미 준비가 완료되었습니다.", "You are already ready." },
                { "lobby.you-are-not-currently-ready", "아직 준비 상태가 아닙니다.", "You are not currently ready." },
                { "lobby.host-permission-is-required", "방장 권한이 필요합니다.", "Host permission is required." },
                { "lobby.the-required-conditions-are-not-met", "필요한 조건이 충족되지 않았습니다.", "The required conditions are not met." },
                { "lobby.the-request-could-not-be-completed", "요청을 수행할 수 없습니다.", "The request could not be completed." },
                { "lobby.request-rejected", "{0} 요청이 거절되었습니다. {1}", "{0} was rejected. {1}" },
                { "lobby.you-can-start-the-match", "경기를 시작할 수 있습니다.", "You can start the match." },
                { "lobby.not-enough-players-to-start-the-match-yet", "인원이 부족해 아직 경기를 시작할 수 없습니다.", "Not enough players to start the match yet." },
                { "lobby.all-players-must-be-ready-before-starting", "모든 플레이어가 준비해야 시작할 수 있습니다.", "All players must be ready before starting." },
                { "lobby.only-the-host-can-start-the-match", "방장만 경기를 시작할 수 있습니다.", "Only the host can start the match." },
                { "lobby.the-match-cannot-start-during-this-lobby-phase", "현재 로비 단계에서는 경기를 시작할 수 없습니다.", "The match cannot start during this lobby phase." },
                { "lobby.the-match-cannot-start-yet", "아직 경기를 시작할 수 없습니다.", "The match cannot start yet." },
                { "lobby.room-capacity-is-currently-full-please-try-again-shortly", "현재 생성 가능한 방 수가 가득 찼습니다. 잠시 후 다시 시도해주세요.", "Room capacity is currently full. Please try again shortly." },
                { "lobby.a-network-error-prevented-room-creation", "네트워크 문제로 방을 만들지 못했습니다.", "A network error prevented room creation." },
                { "lobby.could-not-create-the-room-please-try-again", "방을 만들지 못했습니다. 다시 시도해주세요.", "Could not create the room. Please try again." },
                { "lobby.that-room-code-is-not-valid-please-check-the", "방 코드 형식이 올바르지 않습니다. 코드를 다시 확인해 주세요.", "That room code is not valid. Please check the code and try again." },
                { "lobby.we-could-not-find-that-room-please-check-the", "방을 찾을 수 없습니다. 코드를 다시 확인해 주세요.", "We could not find that room. Please check the code and try again." },
                { "lobby.that-room-is-full-please-enter-a-different-room", "방이 가득 찼습니다. 다른 방 코드를 입력해 주세요.", "That room is full. Please enter a different room code." },
                { "lobby.that-match-has-already-started-please-enter-a-different", "이미 경기가 시작되었습니다. 다른 방 코드를 입력해 주세요.", "That match has already started. Please enter a different room code." },
                { "lobby.the-connection-failed-check-your-network-and-try-again", "연결에 실패했습니다. 네트워크 상태를 확인한 뒤 다시 시도해 주세요.", "The connection failed. Check your network and try again." },
                { "lobby.identity-already-in-room", "같은 계정의 접속 정보가 이 방에 남아 있습니다. 다른 실행 창을 확인하거나 잠시 후 다시 시도해 주세요.", "This account still has connection information in this room. Check other running game windows, or wait a moment and try again." },
                { "lobby.the-service-is-busy-right-now-please-try-again", "현재 접속 인원이 많습니다. 잠시 후 다시 시도해 주세요.", "The service is busy right now. Please try again in a moment." },
                { "lobby.could-not-join-the-room-please-try-again-in", "방에 참가하지 못했습니다. 잠시 후 다시 시도해 주세요.", "Could not join the room. Please try again in a moment." },
                { "lobby.the-countdown-was-cancelled-because-a-player-left", "플레이어가 나가서 카운트다운이 취소되었습니다.", "The countdown was cancelled because a player left." },
                { "lobby.the-match-countdown-was-cancelled", "경기 시작 카운트다운이 취소되었습니다.", "The match countdown was cancelled." },
                { "lobby.you-left-the-party-and-returned-to-the-main", "파티에서 나와 메인 화면으로 돌아왔습니다.", "You left the party and returned to the main menu." },
                { "lobby.the-host-left-so-the-party-has-ended-returned", "방장이 나가서 파티가 종료되었습니다.\n메인 화면으로 돌아왔습니다.", "The host left, so the party has ended.\nReturned to the main menu." },
                { "lobby.connection-lost-returned-to-the-main-menu-please-check", "연결이 끊겨 메인 화면으로 돌아왔습니다.\n연결 상태를 확인해 주세요.", "Connection lost. Returned to the main menu.\nPlease check your connection." },
                { "lobby.the-party-ended-returned-to-the-main-menu", "파티가 종료되어 메인 화면으로 돌아왔습니다.", "The party ended. Returned to the main menu." },
                { "lobby.moving-to-the-match", "본게임으로 이동 중…", "Moving to the match…" },
                { "lobby.checking-the-room", "방을 확인하는 중입니다…", "Checking the room…" },
                { "lobby.please-wait-a-moment", "잠시만 기다려 주세요.", "Please wait a moment." },
                { "lobby.could-not-join-the-room", "방에 참가하지 못했습니다.", "Could not join the room." },
                { "lobby.room-join-confirmed", "방 참가가 확인되었습니다.", "Room join confirmed." },
                { "lobby.loading-the-party-lobby", "파티 로비를 불러오는 중입니다…", "Loading the party lobby…" },
                { "lobby.network-is-getting-ready", "네트워크를 준비하는 중입니다.", "Network is getting ready." },
                { "lobby.you-can-join-when-the-connection-is-ready", "연결이 준비되면 참가할 수 있습니다.", "You can join when the connection is ready." },
                { "lobby.ready-to-join", "참가할 준비가 되었습니다.", "Ready to join." },
                { "lobby.no-room-code-yet", "아직 방 코드가 없습니다.", "No room code yet." },
                { "lobby.select-join-to-check-the-room", "참가를 누르면 방을 확인합니다.", "Select Join to check the room." },
                { "lobby.enter-the-room-code-from-your-friend", "친구에게 받은 방 코드를 입력하세요.", "Enter the room code from your friend." },
                { "lobby.switch", "역할 전환", "Switch" },
                { "lobby.loading-lobby-permissions", "로비 권한 정보를 불러오는 중입니다…", "Loading lobby permissions…" },
                { "lobby.everyone-is-ready-you-can-start-the-match", "모두 준비되었습니다. 경기를 시작할 수 있습니다.", "Everyone is ready. You can start the match." },
                { "lobby.loading-room", "방 정보 확인 중", "Loading room" },
                { "lobby.room-host-checking", "방장  ·  확인 중", "Room Host  ·  Checking" },
                { "lobby.waiting-for-lobby-data-from-network", "Network에서 로비 정보를 기다리고 있습니다.", "Waiting for lobby data from Network." },
                { "lobby.front-yard-practice", "앞마당 연습방", "Front Yard Practice" },
                { "lobby.room-host-player1", "방장  ·  Player1", "Room Host  ·  Player1" },
                { "lobby.ready-up-and-practice-freely-with-your-friends", "준비를 마치고 친구들과 자유롭게 연습하세요.", "Ready up and practice freely with your friends." },
                { "lobby.unnamed-room", "이름 없는 방", "Unnamed Room" },
                { "lobby.multiple-players-prefer-homeowner-final-roles-may-be-randomized", "집주인 희망자가 여러 명입니다. 최종 역할은 무작위로 정해질 수 있습니다.", "Multiple players prefer Homeowner. Final roles may be randomized." },
                { "lobby.check-your-final-role-the-match-is-about-to", "최종 역할을 확인하세요. 경기가 곧 시작됩니다.", "Check your final role. The match is about to begin." },
                { "lobby.all-players-are-moving-to-the-match", "모든 플레이어가 본게임으로 이동하고 있습니다.", "All players are moving to the match." },
                { "lobby.everyone-is-ready-waiting-for-the-host", "모두 준비되었습니다. 방장의 시작을 기다립니다.", "Everyone is ready. Waiting for the host." },
                { "lobby.choose-a-preferred-role-and-ready-up", "희망 역할을 고르고 준비를 완료하세요.", "Choose a preferred role and ready up." },
                { "lobby.you", "나", "You" },
                { "lobby.homeowner-host-ready", "집주인 희망\n방장  ·  준비", "Homeowner\nHost  ·  Ready" },
                { "lobby.thief-ready", "도둑 희망\n준비", "Thief\nReady" },
                { "lobby.checking", "확인 중", "Checking" },
                { "lobby.checking-your-final-role", "최종 역할을 확인하고 있습니다.", "Checking your final role." },
                { "lobby.check-your-final-role-and-objective", "최종 역할과 목표를 확인하세요", "Check your final role and objective" },
                { "lobby.your-final-role-was-assigned-randomly", "최종 역할이 무작위로\n배정되었습니다.", "Your final role was\nassigned randomly." },
                { "lobby.your-preferred-role-was-assigned", "희망한 역할로\n배정되었습니다.", "Your preferred role\nwas assigned." },
                { "lobby.stop-the-thieves-and-protect-the-money-bag", "도둑을 막고 돈보따리를 지키세요", "Stop the thieves and protect the money bag" },
                { "lobby.escape-with-the-money-bag", "돈보따리를 가지고 탈출하세요", "Escape with the money bag" },
                { "lobby.waiting-for-the-network-scene-transition-signal", "Network의 씬 전환 신호를 기다립니다.", "Waiting for the Network scene transition signal." },
                { "lobby.available", "사용 가능", "Available" },
                { "lobby.unavailable", "사용 불가", "Unavailable" },
                { "lobby.no-trap-data", "함정 정보 없음", "No trap data" },
                { "lobby.available-24a5a8", "설치 가능", "Available" },
                { "lobby.unavailable-b40529", "설치 불가", "Unavailable" },
                { "lobby.cancel", "선택 취소", "Cancel" },
                { "lobby.release-in-center", "중앙에서 놓기", "Release in center" },
                { "lobby.tranquilizer", "마취총", "Tranquilizer" },
                { "lobby.taser", "테이저건", "Taser" },
                { "lobby.unknown-weapon", "알 수 없는 무기", "Unknown weapon" },
                { "lobby.lego", "블록 함정", "Block trap" },
                { "lobby.banana", "바나나", "Banana" },
                { "lobby.slime", "슬라임", "Slime" },
                { "lobby.unknown-trap", "알 수 없는 함정", "Unknown trap" },
                { "lobby.settings-are-not-available-yet", "설정을 아직 불러오지 못했습니다.", "Settings are not available yet." },
                { "lobby.lobby-settings-are-not-connected-yet", "로비 설정은 아직 연결되지 않았습니다.", "Lobby settings are not connected yet." },
                { "lobby.creating-a-room", "방을 만드는 중입니다…", "Creating a room…" },
                { "lobby.unready-before-changing-your-role", "준비를 해제한 뒤 역할을 바꿀 수 있습니다.", "Unready before changing your role." },
                { "lobby.room-code-copied", "방 코드를 복사했습니다.", "Room code copied." },
                { "lobby.count", "{0} / {1}", "{0} / {1}" },
                { "lobby.today-s-plan", "오늘의 작전", "TODAY'S PLAN" },
                { "lobby.getout", "GETOUT", "GETOUT" },
                { "lobby.the-laughs-never-go-according-to-plan", "웃음은 계획대로 되지 않는다.", "The laughs never go according to plan." },
                { "lobby.ready-to-make-some-trouble", "친구들과 한 판 벌여볼까요?", "Ready to make some trouble?" },
                { "lobby.create-room", "방 만들기", "Create Room" },
                { "lobby.join-room", "방 참가", "Join Room" },
                { "lobby.settings", "설정", "Settings" },
                { "lobby.exit-game", "게임 종료", "Exit game" },
                { "lobby.click-or-use-arrow-keys-enter-to-confirm", "클릭 또는 방향키로 선택  ·  Enter 확인", "Click or use arrow keys  ·  Enter to confirm" },
                { "lobby.room-code", "방 코드", "Room code" },
                { "lobby.e-g-a7k9q", "예: A7K9Q", "e.g. A7K9Q" },
                { "lobby.paste", "붙여넣기", "Paste" },
                { "lobby.join", "참가", "Join" },
                { "lobby.back-to-main-menu", "시작 화면으로", "Back to main menu" },
                { "lobby.a-room-code-is-required", "빈 입력에서는 참가할 수 없습니다.", "A room code is required." },
                { "lobby.tab-to-move-enter-to-join-esc-to-return", "Tab 이동  ·  Enter 참가  ·  Esc 시작 화면", "Tab to move  ·  Enter to join  ·  Esc to return" },
                { "lobby.code", "방 코드", "Code" },
                { "lobby.a7k9q", "A7K9Q", "A7K9Q" },
                { "lobby.copy", "복사", "Copy" },
                { "lobby.leave", "나가기", "Leave" },
                { "lobby.start-match-29d6e4", "게임 시작", "Start match" },
                { "lobby.g", "G", "G" },
                { "lobby.release-to-select", "키를 놓아 선택", "Release to select" },
                { "lobby.move-to-center-to-cancel", "중앙으로 이동해 취소", "Move to center to cancel" },
                { "lobby.symbol-8a8de8", "?", "?" },
                { "lobby.exit-the-game", "정말 게임을 종료할까요?", "Exit the game?" },
                { "lobby.you-will-leave-the-current-lobby-and-close-the", "현재 로비에서 나가고 게임을 종료합니다.", "You will leave the current lobby and close the game." },
                { "lobby.cancel-be8764", "취소", "Cancel" },
                { "lobby.exit", "종료", "Exit" },
                { "lobby.your-role", "당신의 역할", "YOUR ROLE" },
                { "lobby.primary-objective", "핵심 목표", "PRIMARY OBJECTIVE" },
                { "lobby.starts-in", "경기\n시작까지", "STARTS\nIN" },
                { "lobby.5", "5", "5" },
                { "lobby.plan-your-approach", "먼저 침입을 계획하세요", "PLAN YOUR APPROACH" },
                { "lobby.1-choose-route", "1  침입 경로 선택", "1  Choose route" },
                { "lobby.2-assign-roles", "2  역할 분담", "2  Assign roles" },
                { "lobby.3-wait-in-zone", "3  준비 구역 대기", "3  Wait in zone" },
                { "lobby.the-match-starts-when-preparation-ends", "준비 시간이 끝나면 본게임이 시작됩니다.", "The match starts when preparation ends." },
                { "lobby.starting-weapon", "기본 무기", "STARTING WEAPON" },
                { "lobby.controls", "핵심 조작", "CONTROLS" },
                { "lobby.wasd-move-e-interact-mouse-look", "WASD 이동   E 상호작용   Mouse 시점", "WASD Move   E Interact   Mouse Look" },
                { "lobby.input-locked-the-match-starts-automatically-in-5-seconds", "입력이 잠겼습니다 · 5초 뒤 자동으로 시작합니다", "Input locked · The match starts automatically in 5 seconds" },
                { "lobby.plan-in-motion", "작전 개시!", "Plan in motion!" },
                { "lobby.select-trap", "함정 선택", "Select trap" },
            };
            foreach (bool korean in new[] { true, false })
            {
                string path = root + (korean ? "LobbyKo.asset" : "LobbyEn.asset");
                var table = AssetDatabase.LoadAssetAtPath<StringTable>(path);
                if (table == null)
                {
                    table = ScriptableObject.CreateInstance<StringTable>();
                    table.SharedData = shared;
                    table.LocaleIdentifier = new LocaleIdentifier(korean ? "ko" : "en");
                    AssetDatabase.CreateAsset(table, path);
                }
                for (int i = 0; i < entries.GetLength(0); i++)
                    if (table.GetEntry(entries[i, 0]) == null) table.AddEntry(entries[i, 0], entries[i, korean ? 1 : 2]);
                EditorUtility.SetDirty(table);
            }
            EditorUtility.SetDirty(shared); AssetDatabase.SaveAssets();
        }
    }
}
