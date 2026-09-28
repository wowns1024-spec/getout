using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using Fusion;
using Fusion.Addons.KCC;
using GetOut.Core;
using GetOut.Interaction;
using GetOut.Interaction.Network;
using GetOut.Network;
using GetOut.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GetOut.PlayTests
{
    // <b>KCC 실험 브랜치 실기 연기 검사</b>(feat/kcc-trial, 2026-09-27) — 에디터 MCP 없이 배치 모드에서 2인 경기를 띄워
    // 함정 설치·발동·회수 조준, 금고 3단계, 돈보따리, 문, 총·방망이·케이블타이·빠루를 실제로 돌려 본다.
    // 호스트(집주인)가 깔고, 같은 프로세스의 클라(도둑) 아바타를 호스트 쪽에서 옮겨 밟게 한다.
    //
    //   Unity.exe -batchmode -projectPath <proj> -runTests -testPlatform PlayMode -assemblyNames GetOut.Interaction.PlayTests
    //
    // 결과는 Library/KccSmoke.txt 에 줄줄이 남는다. 실패는 모아서 마지막에 한 번에 보고한다(하나 틀렸다고 나머지를 안 보지 않는다).
    public class KccTrialSmokeTests
    {
        private const string LogFile = "../Library/KccSmoke.txt";
        private static readonly Vector3 Hall = new Vector3(-106f, 0.12f, -47.5f);   // 집주인 스폰 앞 1층 복도(실내, 천장 있음)
        private const BindingFlags Priv = BindingFlags.NonPublic | BindingFlags.Instance;

        private StringBuilder _log;
        private string _logPath;
        private List<string> _failures;
        private NetworkRunner _host;
        private NetworkRunner _client;
        private InteractionLedgerContext _ctx;
        private NetworkObject _me;
        private NetworkObject _thief;
        private PlayerRef _thiefRef;
        private int _meId;
        private int _thiefId;

        private void Note(string s)
        {
            _log.AppendLine(Time.realtimeSinceStartup.ToString("F1") + " " + s);
            File.WriteAllText(_logPath, _log.ToString());
        }

        private void Check(bool ok, string what)
        {
            Note((ok ? "PASS " : "FAIL ") + what);
            if (!ok) _failures.Add(what);
        }

        private IEnumerator WaitUntil(Func<bool> condition, float seconds, string what)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < until)
            {
                bool ok;
                try { ok = condition(); }
                catch (Exception e) { Note("wait '" + what + "' threw " + e.GetType().Name + ": " + e.Message); ok = false; }
                if (ok) { yield break; }
                yield return null;
            }
            Check(false, "timeout: " + what);
        }

        private static NetworkRunner FindRunner(GameMode mode)
        {
            foreach (NetworkRunner r in UnityEngine.Object.FindObjectsByType<NetworkRunner>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (r.GameMode == mode) return r;
            }
            return null;
        }

        private List<T> InHost<T>() where T : Component
        {
            var list = new List<T>();
            foreach (T c in UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (c.gameObject.scene == _host.SimulationUnityScene) list.Add(c);
            }
            return list;
        }

        private static void SetLook(NetworkObject avatar, float pitch, float yaw)
        {
            PlayerLookController look = avatar.GetComponent<PlayerLookController>();
            typeof(PlayerLookController).GetProperty("Pitch", Priv).SetValue(look, pitch);
            typeof(PlayerLookController).GetProperty("Yaw", Priv).SetValue(look, yaw);
            if (avatar.HasInputAuthority) PlayerInputAdapter.SeedLook(yaw, pitch);   // absolute look: the local adapter is authoritative
            KCC kcc = avatar.GetComponent<KCC>();
            if (kcc != null) kcc.SetLookRotation(pitch, yaw);
        }

        // 눈에서 target 을 보게 한다.
        private static void LookAt(NetworkObject avatar, Vector3 target, float eyeHeight = 1.2f)
        {
            Vector3 eye = avatar.transform.position + Vector3.up * eyeHeight;
            Vector3 to = target - eye;
            float pitch = -Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg;
            float yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
            SetLook(avatar, pitch, yaw);
        }

        // KCC.SetPosition is render-data only outside FixedUpdateNetwork; write the fixed data too so the next tick starts there.
        private static void Teleport(NetworkObject avatar, Vector3 position)
        {
            KCC kcc = avatar.GetComponent<KCC>();
            if (kcc == null) { avatar.transform.position = position; return; }
            KCCData d = kcc.FixedData;
            d.BasePosition = position; d.DesiredPosition = position; d.TargetPosition = position;
            d.HasTeleported = true; d.IsSteppingUp = false; d.IsSnappingToGround = false;
            kcc.SetPosition(position, true);
        }

        private static object Call(object target, string method, params object[] args)
        {
            MethodInfo m = target.GetType().GetMethod(method, Priv);
            if (m == null) throw new MissingMethodException(target.GetType().Name, method);
            return m.Invoke(target, args);
        }

        private static object Field(object target, string field)
        {
            FieldInfo f = target.GetType().GetField(field, Priv);
            if (f == null) throw new MissingFieldException(target.GetType().Name, field);
            return f.GetValue(target);
        }

        private NetworkPlacedTrapAuthority NewestTrap(TrapKind kind, HashSet<NetworkPlacedTrapAuthority> known)
        {
            NetworkPlacedTrapAuthority found = null;
            foreach (NetworkPlacedTrapAuthority t in NetworkPlacedTrapAuthority.Live)
            {
                if (t == null || t.gameObject.scene != _host.SimulationUnityScene || t.Kind != kind || known.Contains(t)) continue;
                found = t;
            }
            return found;
        }

        // 복도를 따라 설치 자리를 찾는다 — 미리보기가 초록이 되는 첫 자리에 설치한다(자리 없음·표면 불가·간격은 자리 탓이지 KCC 탓이 아니다).
        private List<Vector3> CandidateSpots(Vector3? preferNear)
        {
            var list = new List<Vector3>();
            for (float dz = -3f; dz <= 19f; dz += 1.6f)
            {
                list.Add(Hall + new Vector3(0f, 0f, dz));
                list.Add(Hall + new Vector3(1.1f, 0f, dz));
                list.Add(Hall + new Vector3(-1.1f, 0f, dz));
            }
            if (preferNear.HasValue)
            {
                Vector3 c = preferNear.Value;
                list.Insert(0, c);
                list.Sort((a, b) => Vector3.Distance(a, c).CompareTo(Vector3.Distance(b, c)));
            }
            return list;
        }

        private IEnumerator Place(TrapKind kind, Vector3 standAt, float pitch, float yaw, Action<NetworkPlacedTrapAuthority> onDone, Vector3? preferNear = null)
        {
            InteractionInputRelay relay = _me.GetComponent<InteractionInputRelay>();
            NetworkTrapPlacementAuthority placement = _me.GetComponent<NetworkTrapPlacementAuthority>();
            var known = new HashSet<NetworkPlacedTrapAuthority>(NetworkPlacedTrapAuthority.Live);
            _ctx.TrapInventory.Grant(_meId, kind, 1);
            Teleport(_me, standAt);
            SetLook(_me, pitch, yaw);
            relay.RequestHoldTrap(kind);
            yield return new WaitForSeconds(0.6f);
            bool valid = false;
            int tries = 0;
            foreach (Vector3 spot in CandidateSpots(preferNear))
            {
                Teleport(_me, spot);
                SetLook(_me, pitch, yaw);
                yield return new WaitForSeconds(0.35f);
                tries++;
                if (placement.Preview.IsShown && placement.Preview.IsValid) { valid = true; break; }
            }
            Note("place " + kind + " held=" + relay.HeldTrapKind + " tries=" + tries + " preview=" + placement.Preview.IsShown + "/" + placement.Preview.IsValid + " reason=" + placement.Preview.Reason + " at " + placement.Preview.Position.ToString("F2") + " me=" + _me.transform.position.ToString("F2"));
            if (!valid) { Check(false, kind + " 설치 자리를 복도에서 못 찾음 (" + placement.Preview.Reason + ")"); onDone(null); yield break; }
            bool began = placement.HostBeginPlacement(kind);
            Note("  HostBeginPlacement=" + began + " placing=" + placement.IsPlacing);
            float hold = _ctx.TrapPlacementSettings.PlaceHoldSeconds;
            yield return WaitUntil(() => !placement.IsPlacing, hold + 3f, "placement of " + kind + " finished");
            yield return new WaitForSeconds(0.5f);
            NetworkPlacedTrapAuthority trap = NewestTrap(kind, known);
            Check(trap != null, kind + " 설치됨");
            if (trap != null) Note("  trap at " + trap.transform.position.ToString("F2") + " up=" + trap.transform.up.ToString("F2") + " armed=" + trap.IsArmed + " owner=" + trap.OwnerActorId);
            onDone(trap);
        }

        private IHostInteractable Aimed(NetworkObject avatar, PlayerRole role)
        {
            InteractionInputRelay relay = avatar.GetComponent<InteractionInputRelay>();
            return Call(relay, "FindAimedInteractable", role) as IHostInteractable;
        }

        private static string NameOf(object o) => o is Component c ? c.name : (o == null ? "null" : o.GetType().Name);

        private IEnumerator PickUpGround(NetworkObject who, PlayerRef whoRef, EquipmentKind kind, Vector3 near)
        {
            _ctx.EquipmentManager.HostCreateGroundItem(kind, near + new Vector3(0f, 0.1f, 1.0f));
            yield return new WaitForSeconds(0.5f);
            NetworkGroundItemAuthority item = null; float bestItem = float.MaxValue;
            foreach (NetworkGroundItemAuthority g in InHost<NetworkGroundItemAuthority>())
            {
                float d = Vector3.Distance(g.transform.position, near);
                if (g.Kind == kind && d < bestItem) { bestItem = d; item = g; }
            }
            Check(item != null, kind + " 바닥 장비가 스폰됨");
            if (item == null) yield break;
            Teleport(who, near);
            yield return new WaitForSeconds(0.4f);
            LookAt(who, item.transform.position);
            yield return new WaitForSeconds(0.3f);
            {
                var layers = (LayerMask)Field(item, "_sightBlockingLayers");
                float probeHeight = (float)Field(item, "_sightProbeHeight");
                bool built = ActorSnapshotProbe.TryBuild(_host, _ctx, whoRef, item.transform.position, item.transform,
                    InteractionLayers.Resolve(layers), probeHeight, _ctx.MatchElapsedSeconds, out ActorSnapshot snap);
                Note("  pickup snapshot built=" + built + " dist=" + snap.DistanceToTarget.ToString("F2") + " los=" + snap.HasLineOfSight + " inc=" + snap.Incapacitation + " role=" + snap.Role + " item at " + item.transform.position.ToString("F2") + " who at " + who.transform.position.ToString("F2"));
            }
            item.HostInteractPressed(whoRef);
            yield return new WaitForSeconds(0.4f);
            int id = ActorIds.From(whoRef);
            Check(_ctx.Equipment.Carries(id, kind), (whoRef == _host.LocalPlayer ? "집주인" : "도둑") + " " + kind + " 줍기");
        }

        [UnityTest, Timeout(1200000)]
        public IEnumerator KCC_함정_금고_아이템_연기()
        {
            _logPath = Path.Combine(Application.dataPath, LogFile);
            _log = new StringBuilder();
            _failures = new List<string>();
            Application.runInBackground = true;
            Note("start");

            // 1. 부트스트랩 → 로비 → 방 만들기 → 원시 클라 합류 → 역할·준비 → 시작
            SceneManager.LoadScene(0);
            yield return WaitUntil(() => NetworkServices.Instance != null && NetworkServices.Instance.Session != null && NetworkServices.Instance.Session.CanCreateRoom, 90f, "lobby ready");
            NetworkServices services = NetworkServices.Instance;
            services.Session.RequestCreateRoom();
            yield return WaitUntil(() => services.Session.IsInLobby, 40f, "in lobby");
            yield return WaitUntil(() => (_host = FindRunner(GameMode.Host)) != null && _host.SessionInfo != null && _host.SessionInfo.IsValid, 20f, "host session");
            var go = new GameObject("RawClientRunner");
            UnityEngine.Object.DontDestroyOnLoad(go);
            _client = go.AddComponent<NetworkRunner>();
            _client.ProvideInput = false;
            var sm = go.AddComponent<NetworkSceneManagerDefault>();
            var args = new StartGameArgs { GameMode = GameMode.Client, SessionName = _host.SessionInfo.Name, SceneManager = sm, Scene = SceneRef.FromIndex(1) };
            _client.StartGame(args);
            yield return WaitUntil(() => services.Lobby != null && services.Lobby.Players.Count >= 2 && _client.IsRunning && _client.LocalPlayer != PlayerRef.None, 90f, "client joined");
            ILobbyService lobby = services.Lobby;
            var coord = lobby as LobbyCoordinator;
            Check(coord != null, "lobby coordinator");
            lobby.RequestChangePreferredRole(RolePreference.Homeowner);
            lobby.RequestSetReady(true);
            var clientId = new PlayerId(_client.LocalPlayer.RawEncoded);
            coord.HandleRequest(clientId, LobbyRequestKind.ChangePreferredRole, RolePreference.Thief, false);
            coord.HandleRequest(clientId, LobbyRequestKind.SetReady, RolePreference.Thief, true);
            yield return WaitUntil(() => lobby.Permissions.CanStartGame, 20f, "can start");
            lobby.RequestStartGame();
            yield return WaitUntil(() =>
            {
                if (services.Lobby != null) return false;
                _ctx = null;
                foreach (InteractionLedgerContext c in UnityEngine.Object.FindObjectsByType<InteractionLedgerContext>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                {
                    if (c.gameObject.scene == _host.SimulationUnityScene) _ctx = c;
                }
                if (_ctx == null) return false;
                int n = 0;
                foreach (PlayerRef p in _host.ActivePlayers)
                {
                    if (_host.TryGetPlayerObject(p, out NetworkObject av) && av != null && av.gameObject.scene == _host.SimulationUnityScene)
                    {
                        n++;
                        if (p == _host.LocalPlayer) _me = av; else { _thief = av; _thiefRef = p; }
                    }
                }
                return n >= 2 && _me != null && _thief != null;
            }, 120f, "match ready");
            Note("match phase=" + services.CurrentMatchPhase + " me=" + (_me != null) + " thief=" + (_thief != null));
            if (_me == null || _thief == null) { NUnit.Framework.Assert.Fail(string.Join("\n", _failures)); yield break; }
            _meId = ActorIds.From(_host.LocalPlayer);
            _thiefId = ActorIds.From(_thiefRef);
            yield return new WaitForSeconds(2f);
            Note("spawn: me=" + _me.transform.position.ToString("F2") + " thief=" + _thief.transform.position.ToString("F2"));
            Check(Vector3.Distance(_me.transform.position, new Vector3(-106f, 0f, -50.5f)) < 3f, "집주인이 스폰 지점에 선다 (" + _me.transform.position.ToString("F2") + ")");

            // 2. KCC 접지: 도둑을 복도에 세우면 서 있어야 한다
            Teleport(_thief, Hall + new Vector3(2f, 0.3f, 0f));
            yield return new WaitForSeconds(1.5f);
            KCC thiefKcc = _thief.GetComponent<KCC>();
            Note("thief after teleport pos=" + _thief.transform.position.ToString("F2") + " grounded=" + (thiefKcc != null && thiefKcc.FixedData.IsGrounded));
            Check(thiefKcc != null && thiefKcc.FixedData.IsGrounded && Vector3.Distance(_thief.transform.position, Hall + new Vector3(2f, 0f, 0f)) < 0.6f, "KCC 도둑이 복도 바닥에 선다");

            PlayerHealthController thiefHealth = _thief.GetComponent<PlayerHealthController>();
            PlayerHealthController myHealth = _me.GetComponent<PlayerHealthController>();
            InteractionInputRelay myRelay = _me.GetComponent<InteractionInputRelay>();
            InteractionInputRelay thiefRelay = _thief.GetComponent<InteractionInputRelay>();

            // 준비 국면이 끝나야 함정·공격이 먹는다 — 기다린다
            yield return WaitUntil(() => _ctx.MatchElapsedSeconds >= 0f, 150f, "preparation over");
            Note("elapsed=" + _ctx.MatchElapsedSeconds.ToString("F1"));
            Teleport(_thief, Hall + new Vector3(2f, 0.3f, 0f));
            yield return new WaitForSeconds(0.5f);

            float hpBefore;

            // 3. 문 — 도둑이 가장 가까운 문을 열고 닫는다 (도둑은 준비 국면에 문을 못 연다 — 본게임에서)
            {
                NetworkDoorAuthority door = null; float best = float.MaxValue;
                foreach (NetworkDoorAuthority d in InHost<NetworkDoorAuthority>())
                {
                    float dist = Vector3.Distance(d.transform.position, Hall);
                    if (Mathf.Abs(d.transform.position.y - Hall.y) > 1.5f) continue;   // same floor only
                    if (dist < best) { best = dist; door = d; }
                }
                Check(door != null, "문이 있다");
                if (door != null)
                {
                    Vector3 point = (Vector3)typeof(NetworkDoorAuthority).GetProperty("InteractionPoint", Priv).GetValue(door);
                    Note("door " + door.name + " at " + door.transform.position.ToString("F2") + " point=" + point.ToString("F2") + " open=" + door.IsOpen);
                    bool before = door.IsOpen;
                    bool toggled = false;
                    Vector3[] sides = { door.transform.forward, -door.transform.forward, door.transform.right, -door.transform.right };
                    for (int s = 0; s < sides.Length && !toggled; s++)
                    {
                        Vector3 stand = new Vector3(point.x, Hall.y, point.z) + sides[s] * 1.2f;
                        Teleport(_thief, stand);
                        yield return new WaitForSeconds(0.5f);
                        LookAt(_thief, point);
                        yield return new WaitForSeconds(0.3f);
                        door.HostInteractPressed(_thiefRef);
                        yield return new WaitForSeconds(0.4f);
                        toggled = door.IsOpen != before;
                        Note("  side " + s + " stand=" + stand.ToString("F2") + " open=" + door.IsOpen);
                    }
                    Check(toggled, "문 열림 토글");
                    if (toggled)
                    {
                        door.HostInteractPressed(_thiefRef);
                        yield return new WaitForSeconds(0.4f);
                        Check(door.IsOpen == before, "문 다시 닫힘");
                    }
                }
            }


            // 11. 마취총(집주인→도둑: 수면) · 테이저(도둑→집주인: 무력화)
            {
                Vector3 a = Hall + new Vector3(1.1f, 0f, -2.5f), b = Hall + new Vector3(1.1f, 0f, 1.5f);   // 스폰 근처, 함정 깔기 전
                yield return WaitUntil(() => !_ctx.LaunchHang.IsInFlight(_thiefId, _ctx.MatchElapsedSeconds) && !thiefHealth.TryGetIncapacitation(out _), 15f, "thief landed and recovered before weapons");
                Teleport(_me, a); Teleport(_thief, b);
                yield return new WaitForSeconds(0.6f);
                LookAt(_me, _thief.transform.position + Vector3.up * 1.0f);
                LookAt(_thief, _me.transform.position + Vector3.up * 1.0f);
                Call(myRelay, "HostHoldSlot", 1);
                Call(thiefRelay, "HostHoldSlot", 1);
                yield return new WaitForSeconds(0.5f);
                Note("weapons: me slot=" + myRelay.HeldSlot + "/" + myRelay.HeldEquipmentKind + " thief slot=" + thiefRelay.HeldSlot + "/" + thiefRelay.HeldEquipmentKind
                    + " thief at " + _thief.transform.position.ToString("F2") + " grounded=" + thiefKcc.FixedData.IsGrounded + " inc=" + (thiefHealth.TryGetIncapacitation(out IncapacitationKind k0) ? k0.ToString() : "None"));
                var victim = Call(myRelay, "FindRangedVictim", _ctx.WeaponRule.Settings.RangeFor(EquipmentKind.TranquilizerGun)) as NetworkObject;
                Note("  ranged victim = " + (victim != null ? victim.name : "null"));
                Call(myRelay, "HandleFire");
                yield return new WaitForSeconds(0.5f);
                bool asleep = thiefHealth.TryGetIncapacitation(out IncapacitationKind k1);
                Note("tranq → thief inc=" + k1 + " seq=" + myRelay.AttackSequence);
                Check(asleep && k1 == IncapacitationKind.Asleep, "마취총에 도둑이 잠든다 (" + k1 + ")");
                yield return WaitUntil(() => !thiefHealth.TryGetIncapacitation(out _), 12f, "sleep over");
                LookAt(_thief, _me.transform.position + Vector3.up * 1.0f);
                yield return new WaitForSeconds(0.3f);
                Call(thiefRelay, "HandleFire");
                yield return new WaitForSeconds(0.5f);
                bool disabled = myHealth.TryGetIncapacitation(out IncapacitationKind k2);
                Note("taser → me inc=" + k2 + " seq=" + thiefRelay.AttackSequence);
                Check(disabled && k2 == IncapacitationKind.Disabled, "테이저에 집주인이 무력화된다 (" + k2 + ")");
                yield return WaitUntil(() => !myHealth.TryGetIncapacitation(out _), 10f, "disable over");
            }

            // 4. 레고 — 밟으면 발동·행동 불가
            NetworkPlacedTrapAuthority lego = null;
            Vector3 legoSpot = Hall + new Vector3(0f, 0f, 3.5f);
            yield return Place(TrapKind.Lego, legoSpot + new Vector3(0f, 0f, -1.5f), 45f, 0f, t => lego = t);
            if (lego != null)
            {
                hpBefore = thiefHealth.CurrentHealth;
                Teleport(_thief, lego.transform.position + Vector3.up * 0.05f);
                yield return new WaitForSeconds(1.5f);
                Note("lego triggers=" + lego.TriggerCount + " speed=" + thiefHealth.CurrentSpeedMultiplier.ToString("F2") + " hp " + hpBefore + "→" + thiefHealth.CurrentHealth);
                Check(lego.TriggerCount > 0, "레고 발동");
                Check(thiefHealth.CurrentHealth < hpBefore, "레고 피해");
                Check(thiefHealth.CurrentSpeedMultiplier < 0.99f, "레고 둔화");
                yield return WaitUntil(() => thiefHealth.CurrentSpeedMultiplier > 0.99f, 15f, "lego slow over");
            }

            // 5. 바나나 — 넉백
            NetworkPlacedTrapAuthority banana = null;
            Vector3 bananaSpot = Hall + new Vector3(0f, 0f, 7f);
            yield return Place(TrapKind.Banana, bananaSpot + new Vector3(0f, 0f, -1.5f), 45f, 0f, t => banana = t);
            if (banana != null)
            {
                Vector3 before = banana.transform.position + Vector3.up * 0.05f;
                SetLook(_thief, 0f, 0f);
                Teleport(_thief, before);
                yield return new WaitForSeconds(1.5f);
                Vector3 moved = _thief.transform.position - before; moved.y = 0f;
                Note("banana triggers=" + banana.TriggerCount + " moved=" + moved.magnitude.ToString("F2"));
                Check(banana.TriggerCount > 0, "바나나 발동");
                Check(moved.magnitude > 0.8f, "바나나 넉백으로 밀림");
                yield return WaitUntil(() => !thiefHealth.TryGetIncapacitation(out _), 15f, "banana recovery");
            }

            // 6. 슬라임 — 둔화
            NetworkPlacedTrapAuthority slime = null;
            Vector3 slimeSpot = Hall + new Vector3(0f, 0f, 10.5f);
            yield return Place(TrapKind.Slime, slimeSpot + new Vector3(0f, 0f, -1.5f), 45f, 0f, t => slime = t);
            if (slime != null)
            {
                Teleport(_thief, slime.transform.position + Vector3.up * 0.05f);
                yield return new WaitForSeconds(1.2f);
                Note("slime triggers=" + slime.TriggerCount + " speed=" + thiefHealth.CurrentSpeedMultiplier.ToString("F2"));
                Check(slime.TriggerCount > 0, "슬라임 발동");
                Check(thiefHealth.CurrentSpeedMultiplier < 0.99f, "슬라임 둔화");
            }

            // 7. 밀가루 — 천장 설치, 슬라임 바로 위 (회수 조준 검사에 쓴다)
            NetworkPlacedTrapAuthority flour = null;
            Vector3 flourStand = slime != null ? slime.transform.position + new Vector3(0f, 0f, -0.8f) : slimeSpot;
            flourStand.y = Hall.y;
            yield return Place(TrapKind.Flour, flourStand, -60f, 0f, t => flour = t, flourStand);
            if (flour != null)
            {
                Check(flour.transform.position.y > 1.8f, "밀가루가 천장에 붙음 (y=" + flour.transform.position.y.ToString("F2") + ")");
                Note("  flour xz distance to slime=" + (slime != null ? Vector3.Distance(new Vector3(flour.transform.position.x, 0f, flour.transform.position.z), new Vector3(slime.transform.position.x, 0f, slime.transform.position.z)).ToString("F2") : "n/a"));
                Vector3 aimStand = slime != null ? slime.transform.position + new Vector3(0f, 0f, -1.0f) : flourStand;
                aimStand.y = Hall.y;
                Teleport(_me, aimStand);
                yield return new WaitForSeconds(0.3f);
                LookAt(_me, flour.transform.position);
                yield return new WaitForSeconds(0.5f);
                IHostInteractable aimed = Aimed(_me, PlayerRole.Homeowner);
                Note("aimed(flour) from " + _me.transform.position.ToString("F2") + " → " + NameOf(aimed));
                Check(ReferenceEquals(aimed, flour), "천장 밀가루를 겨누면 밀가루가 잡힌다(슬라임 아님): " + NameOf(aimed));
                if (slime != null)
                {
                    LookAt(_me, slime.transform.position + Vector3.up * 0.1f);
                    yield return new WaitForSeconds(0.5f);
                    IHostInteractable aimedSlime = Aimed(_me, PlayerRole.Homeowner);
                    Note("aimed(slime) → " + NameOf(aimedSlime));
                    Check(ReferenceEquals(aimedSlime, slime), "바닥 슬라임을 겨누면 슬라임이 잡힌다: " + NameOf(aimedSlime));
                }
                // 실제 회수
                Teleport(_thief, Hall + new Vector3(2f, 0.3f, 0f));
                Vector3 retrieveStand = flour.transform.position + new Vector3(0f, 0f, -1.5f); retrieveStand.y = Hall.y;
                Teleport(_me, retrieveStand);
                yield return new WaitForSeconds(0.3f);
                LookAt(_me, flour.transform.position);
                yield return new WaitForSeconds(0.5f);
                int flourBefore = _ctx.TrapInventory.CountOf(_meId, TrapKind.Flour);
                flour.HostInteractPressed(_host.LocalPlayer);
                yield return new WaitForSeconds(_ctx.TrapPlacementSettings.RetrieveHoldSeconds + 1f);
                int flourAfter = _ctx.TrapInventory.CountOf(_meId, TrapKind.Flour);
                Note("retrieve flour: inventory " + flourBefore + "→" + flourAfter + " alive=" + (flour != null));
                Check(flourAfter == flourBefore + 1, "밀가루 회수로 재고가 는다");
                Check(flour == null || flour.Object == null || !flour.Object.IsValid, "회수된 밀가루가 사라진다");
            }

            // 8. 바닥붕괴 — 밟으면 꺼지고 떨어지며 피해
            NetworkPlacedTrapAuthority collapse = null;
            Vector3 collapseSpot = Hall + new Vector3(0f, 0f, 14f);
            yield return Place(TrapKind.Collapse, collapseSpot + new Vector3(0f, 0f, -1.5f), 45f, 0f, t => collapse = t);
            if (collapse != null)
            {
                hpBefore = thiefHealth.CurrentHealth;
                float floorY = collapse.transform.position.y;
                Teleport(_thief, collapse.transform.position + Vector3.up * 0.05f);
                float lowest = floorY;
                float until = Time.realtimeSinceStartup + 3f;
                while (Time.realtimeSinceStartup < until)
                {
                    lowest = Mathf.Min(lowest, _thief.transform.position.y);
                    yield return null;
                }
                Note("collapse triggers=" + collapse.TriggerCount + " thief y " + floorY.ToString("F2") + "→" + _thief.transform.position.y.ToString("F2") + " lowest=" + lowest.ToString("F2") + " hp " + hpBefore + "→" + thiefHealth.CurrentHealth + " grounded=" + thiefKcc.FixedData.IsGrounded);
                Check(collapse.TriggerCount > 0, "바닥붕괴 발동");
                Check(lowest < floorY - 0.8f, "바닥붕괴로 떨어짐");
                Check(thiefHealth.CurrentHealth < hpBefore, "바닥붕괴 피해");
                float hpAfterFall = thiefHealth.CurrentHealth;
                yield return new WaitForSeconds(2f);
                Note("  2s later y=" + _thief.transform.position.y.ToString("F2") + " hp=" + thiefHealth.CurrentHealth + " grounded=" + thiefKcc.FixedData.IsGrounded);
                Check(Mathf.Approximately(thiefHealth.CurrentHealth, hpAfterFall) || thiefHealth.CurrentHealth > hpAfterFall, "바닥붕괴 피해는 한 번뿐");
                Check(thiefKcc.FixedData.IsGrounded, "떨어진 뒤 아래층에 선다");
                // 회수 조준: 구멍 위 발자국 상자
                Teleport(_me, collapse.transform.position + new Vector3(0f, 0.1f, -1.6f));
                yield return new WaitForSeconds(0.3f);
                LookAt(_me, collapse.transform.position + Vector3.up * 0.1f);
                yield return new WaitForSeconds(0.5f);
                IHostInteractable aimed = Aimed(_me, PlayerRole.Homeowner);
                Note("aimed(collapse) → " + NameOf(aimed));
                Check(ReferenceEquals(aimed, collapse), "발동한 바닥붕괴를 겨누면 잡힌다: " + NameOf(aimed));
            }

            // 10. 주먹 기계 — 벽에 설치, 앞을 지나면 밀린다
            NetworkPlacedTrapAuthority punch = null;
            {
                Vector3 stand = Hall + new Vector3(0f, 0f, 1.5f);
                Teleport(_thief, Hall + new Vector3(2f, 0.3f, 0f));
                yield return new WaitForSeconds(0.5f);
                yield return Place(TrapKind.Punch, stand, 0f, 90f, t => punch = t);
                if (punch == null)
                {
                    yield return Place(TrapKind.Punch, stand, 0f, -90f, t => punch = t);
                }
                if (punch != null)
                {
                    Vector3 before = punch.transform.position + punch.transform.up * 2.2f;
                    before.y = Hall.y + 0.05f;
                    Note("  punch inFlight=" + _ctx.LaunchHang.IsInFlight(_thiefId, _ctx.MatchElapsedSeconds) + " armed=" + punch.IsArmed);
                    for (int step = 0; step <= 12; step++)   // 걸어 들어가듯 0.1m 씩 — 트리거 진입 콜백이 나도록
                    {
                        Teleport(_thief, before - punch.transform.up * (0.1f * step));
                        yield return null; yield return null;
                    }
                    before = _thief.transform.position;
                    yield return new WaitForSeconds(1.5f);
                    Vector3 moved = _thief.transform.position - before; moved.y = 0f;
                    Note("punch triggers=" + punch.TriggerCount + " moved=" + moved.magnitude.ToString("F2"));
                    Check(punch.TriggerCount > 0, "주먹 기계 발동");
                    Check(moved.magnitude > 0.8f, "주먹 기계에 밀림");
                    yield return WaitUntil(() => !thiefHealth.TryGetIncapacitation(out _), 15f, "punch recovery");
                }
            }

            // 9. 바운스 — 밟으면 솟는다
            NetworkPlacedTrapAuthority bounce = null;
            Vector3 bounceSpot = Hall + new Vector3(0f, 0f, 17.5f);
            Teleport(_thief, Hall + new Vector3(2f, 0.3f, 0f));
            yield return new WaitForSeconds(1f);
            yield return Place(TrapKind.Bounce, bounceSpot + new Vector3(0f, 0f, -1.5f), 45f, 0f, t => bounce = t);
            if (bounce != null)
            {
                float startY = bounce.transform.position.y;
                Teleport(_thief, bounce.transform.position + Vector3.up * 0.05f);
                float maxY = startY;
                float until = Time.realtimeSinceStartup + 2.5f;
                while (Time.realtimeSinceStartup < until)
                {
                    maxY = Mathf.Max(maxY, _thief.transform.position.y);
                    yield return null;
                }
                Note("bounce triggers=" + bounce.TriggerCount + " maxY-start=" + (maxY - startY).ToString("F2"));
                Check(bounce.TriggerCount > 0, "바운스 발동");
                Check(maxY - startY > 1.0f, "바운스로 솟음");
                yield return new WaitForSeconds(2f);
            }

            // 12. 금고 — 도둑이 조작: 다이얼(정답 제출) → 자물쇠(존 안 틱 4연속) → 열기(게이지) → 돈보따리
            List<NetworkSafeAuthority> safes = InHost<NetworkSafeAuthority>();
            Note("safes=" + safes.Count);
            Check(safes.Count > 0, "금고가 있다");
            if (safes.Count > 0)
            {
                NetworkSafeAuthority safe = safes[0];
                Vector3 stand = safe.transform.position + safe.transform.forward * 1.5f; stand.y = safe.transform.position.y + 0.1f;
                Teleport(_thief, stand);
                yield return new WaitForSeconds(0.6f);
                LookAt(_thief, safe.transform.position + Vector3.up * 0.5f);
                yield return new WaitForSeconds(0.3f);
                Note("safe " + safe.name + " at " + safe.transform.position.ToString("F2") + " stage=" + safe.Stage + " thief at " + _thief.transform.position.ToString("F2"));
                safe.HostInteractPressed(_thiefRef);
                yield return new WaitForSeconds(0.4f);
                if (safe.OperatorActorId != _thiefId)
                {
                    // 앞이 막혔을 수 있다 — 뒤쪽·옆쪽도 시도
                    Vector3[] sides = { -safe.transform.forward, safe.transform.right, -safe.transform.right };
                    for (int s = 0; s < sides.Length && safe.OperatorActorId != _thiefId; s++)
                    {
                        Teleport(_thief, safe.transform.position + sides[s] * 1.5f + Vector3.up * 0.1f);
                        yield return new WaitForSeconds(0.5f);
                        LookAt(_thief, safe.transform.position + Vector3.up * 0.5f);
                        yield return new WaitForSeconds(0.3f);
                        safe.HostInteractPressed(_thiefRef);
                        yield return new WaitForSeconds(0.4f);
                    }
                }
                Check(safe.OperatorActorId == _thiefId, "도둑이 금고 조작자가 된다 (op=" + safe.OperatorActorId + ")");
                if (safe.OperatorActorId == _thiefId)
                {
                    object progress = Field(safe, "_progress");
                    string secret = (string)Field(progress, "_secret");
                    safe.HostSubmitDialGuess(_thiefRef, "1234");
                    yield return new WaitForSeconds(0.3f);
                    Note("dial wrong guess → stage=" + safe.Stage + " miss=" + safe.DialMissCount + " records=" + safe.DialRecordCount);
                    Check(safe.Stage == SafeStage.Dial && safe.DialRecordCount == 1, "틀린 다이얼은 기록만 남고 단계 유지");
                    safe.HostSubmitDialGuess(_thiefRef, secret);
                    yield return new WaitForSeconds(0.3f);
                    Note("dial secret → stage=" + safe.Stage);
                    Check(safe.Stage == SafeStage.Lock, "정답 다이얼로 자물쇠 단계");
                    // 자물쇠: 존 안의 틱을 계산해 누른다
                    var lockSettings = (SafeLockBarSettings)Field(safe, "_lockBarSettings");
                    int attempts = 0;
                    float lockUntil = Time.realtimeSinceStartup + 20f;
                    while (safe.Stage == SafeStage.Lock && Time.realtimeSinceStartup < lockUntil && attempts < 12)
                    {
                        yield return WaitUntil(() => _host.Tick >= safe.LockBarStartTick, 5f, "lock bar started");
                        int start = safe.LockBarStartTick; int hitTick = -1;
                        for (int t = Math.Max(start, (int)_host.Tick); t < start + 400 && hitTick < 0; t++)
                        {
                            if (SafeLockBar.Judge(t, start, _host.TickRate, in lockSettings, safe.LockZoneCenter01, safe.LockZoneHalfWidth01)) hitTick = t;
                        }
                        Note("  lock attempt " + attempts + " start=" + start + " now=" + _host.Tick + " zone=" + safe.LockZoneCenter01.ToString("F2") + "±" + safe.LockZoneHalfWidth01.ToString("F2") + " hitTick=" + hitTick + " streak=" + safe.LockStreakState);
                        if (hitTick < 0) break;
                        safe.HostPressMinigameKey(_thiefRef, hitTick);
                        attempts++;
                        yield return new WaitForSeconds(0.2f);
                    }
                    Note("lock → stage=" + safe.Stage + " streak=" + safe.LockStreakState + " attempts=" + attempts);
                    Check(safe.Stage == SafeStage.Open, "자물쇠 4연속으로 열기 단계");
                    if (safe.Stage == SafeStage.Open)
                    {
                        safe.HostTapOpen(_thiefRef);
                        yield return new WaitForSeconds(0.3f);
                        Check(safe.OpenProgress01 > 0f, "연타로 게이지가 오른다 (" + safe.OpenProgress01.ToString("F2") + ")");
                        safe.HostAddOpenProgress(_thiefRef, 100f);
                        yield return new WaitForSeconds(0.4f);
                    }
                    Note("open → stage=" + safe.Stage + " bag=" + (_ctx.MoneyBagAuthority != null ? _ctx.MoneyBagAuthority.Location.ToString() : "none"));
                    Check(safe.Stage == SafeStage.Opened, "금고가 열린다");
                }
                // 돈보따리 — 바닥으로 나온 뒤 도둑이 집고 떨어뜨린다
                NetworkMoneyBagAuthority bag = _ctx.MoneyBagAuthority;
                Check(bag != null, "돈보따리가 등록돼 있다");
                if (bag != null && safe.Stage == SafeStage.Opened)
                {
                    Check(bag.Location == MoneyBagLocation.OnGround, "열린 금고에서 돈보따리가 바닥에 나온다 (" + bag.Location + ")");
                    Teleport(_thief, bag.transform.position + new Vector3(0f, 0.1f, -1.0f));
                    yield return new WaitForSeconds(0.5f);
                    LookAt(_thief, bag.transform.position);
                    yield return new WaitForSeconds(0.3f);
                    IHostInteractable aimedBag = Aimed(_thief, PlayerRole.Thief);
                    Note("aimed(bag) → " + NameOf(aimedBag));
                    bag.HostInteractPressed(_thiefRef);
                    yield return new WaitForSeconds(0.4f);
                    Note("bag pickup → " + bag.Location + " carrier=" + _ctx.MoneyBag.CarrierId);
                    Check(bag.Location == MoneyBagLocation.Carried && _ctx.MoneyBag.CarrierId == _thiefId, "도둑이 돈보따리를 든다");
                    Call(thiefRelay, "HandleDrop");
                    yield return new WaitForSeconds(0.4f);
                    Note("bag drop → " + bag.Location);
                    Check(bag.Location == MoneyBagLocation.OnGround, "돈보따리를 떨어뜨린다");
                    yield return new WaitForSeconds((float)Field(_ctx, "_repickupBlockSeconds") + 0.5f);
                    bag.HostInteractPressed(_thiefRef);
                    yield return new WaitForSeconds(0.4f);
                    Check(bag.Location == MoneyBagLocation.Carried, "다시 집는다");
                }
                // 빠루 — 두 번째 금고가 있으면 한 단계 생략
                if (safes.Count > 1)
                {
                    NetworkSafeAuthority safe2 = safes[1];
                    Vector3 near = safe2.transform.position + safe2.transform.forward * 1.5f; near.y = safe2.transform.position.y + 0.1f;
                    yield return PickUpGround(_thief, _thiefRef, EquipmentKind.Crowbar, near);
                    Call(thiefRelay, "HostHoldSlot", 2);
                    yield return new WaitForSeconds(0.4f);
                    Note("crowbar held: slot=" + thiefRelay.HeldSlot + " kind=" + thiefRelay.HeldEquipmentKind + " heldItem=" + _ctx.GetHeldItem(_thiefRef));
                    SafeStage before = safe2.Stage;
                    Teleport(_thief, near);
                    yield return new WaitForSeconds(0.4f);
                    LookAt(_thief, safe2.transform.position + Vector3.up * 0.5f);
                    yield return new WaitForSeconds(0.3f);
                    safe2.HostInteractPressed(_thiefRef);
                    yield return new WaitForSeconds(0.5f);
                    Note("crowbar on safe2: " + before + "→" + safe2.Stage + " op=" + safe2.OperatorActorId + " carries=" + _ctx.Equipment.Carries(_thiefId, EquipmentKind.Crowbar));
                    Check(safe2.Stage != before, "빠루로 금고 단계를 건너뛴다");
                    Check(!_ctx.Equipment.Carries(_thiefId, EquipmentKind.Crowbar), "빠루가 소모된다");
                }
                else
                {
                    Note("SKIP 빠루 — 금고가 하나뿐");
                }
            }

            // 13. 야구방망이 — 도둑이 집주인을 친다(피해·넉백), 집주인이 도둑을 기절시키고 케이블타이로 묶는다
            {
                Vector3 a = Hall + new Vector3(1.1f, 0f, -2.5f), b = Hall + new Vector3(1.1f, 0f, -0.7f);   // 스폰 근처 — 구멍 없는 자리
                if (_ctx.MoneyBag.CarrierId == _thiefId) { Call(thiefRelay, "HandleDrop"); yield return new WaitForSeconds(0.3f); }
                yield return PickUpGround(_thief, _thiefRef, EquipmentKind.BaseballBat, b);
                yield return PickUpGround(_me, _host.LocalPlayer, EquipmentKind.BaseballBat, a);
                Teleport(_me, a); Teleport(_thief, b);
                yield return new WaitForSeconds(0.6f);
                Call(thiefRelay, "HostHoldSlot", 2);
                Call(myRelay, "HostHoldSlot", 2);
                yield return new WaitForSeconds(0.4f);
                Note("bat: me=" + myRelay.HeldSlot + "/" + myRelay.HeldEquipmentKind + " thief=" + thiefRelay.HeldSlot + "/" + thiefRelay.HeldEquipmentKind);
                LookAt(_thief, _me.transform.position + Vector3.up * 1.0f);
                yield return new WaitForSeconds(0.3f);
                float myHp = myHealth.CurrentHealth; Vector3 myPos = _me.transform.position;
                Call(thiefRelay, "HandleFire");
                yield return new WaitForSeconds(0.8f);
                Vector3 pushed = _me.transform.position - myPos; pushed.y = 0f;
                Note("bat thief→me hp " + myHp + "→" + myHealth.CurrentHealth + " pushed=" + pushed.magnitude.ToString("F2"));
                Check(myHealth.CurrentHealth < myHp, "방망이에 집주인 피해");
                Check(pushed.magnitude > 0.5f, "방망이 넉백");
                // 집주인이 도둑을 기절시킨다
                float thiefHp = thiefHealth.CurrentHealth;
                for (int i = 0; i < 4 && !_ctx.KnockoutSource.TryGetKnockoutRemaining(_thiefId, out _); i++)
                {
                    Teleport(_me, a); Teleport(_thief, b);
                    yield return new WaitForSeconds(0.4f);
                    LookAt(_me, _thief.transform.position + Vector3.up * 1.0f);
                    yield return new WaitForSeconds(0.2f);
                    Call(myRelay, "HandleFire");
                    yield return new WaitForSeconds(1.4f);
                    Note("  swing " + i + " thief hp=" + thiefHealth.CurrentHealth);
                }
                bool ko = _ctx.KnockoutSource.TryGetKnockoutRemaining(_thiefId, out float koLeft);
                Note("knockout=" + ko + " left=" + koLeft.ToString("F1") + " hp " + thiefHp + "→" + thiefHealth.CurrentHealth);
                Check(ko, "방망이로 도둑 기절");
                if (ko)
                {
                    _ctx.Equipment.GrantCableTies(_meId, 1);
                    int tiesBefore = _ctx.Equipment.CableTieCount(_meId);
                    NetworkRestraintAuthority restraint = _thief.GetComponent<NetworkRestraintAuthority>();
                    Check(restraint != null, "도둑에 속박 어댑터가 있다");
                    if (restraint != null)
                    {
                        Teleport(_me, _thief.transform.position + new Vector3(0f, 0.1f, -1.2f));
                        yield return new WaitForSeconds(0.4f);
                        LookAt(_me, _thief.transform.position + Vector3.up * 0.5f);
                        yield return new WaitForSeconds(0.3f);
                        IHostInteractable aimedThief = Aimed(_me, PlayerRole.Homeowner);
                        Note("aimed(knocked thief) → " + NameOf(aimedThief) + " candidate=" + restraint.IsCandidateFor(_host.LocalPlayer, PlayerRole.Homeowner));
                        Check(ReferenceEquals(aimedThief, restraint), "기절한 도둑을 겨누면 속박 대상이 잡힌다");
                        restraint.HostRequestBeginHold(_host.LocalPlayer);
                        yield return WaitUntil(() => restraint.IsRestrained, 6f, "restrain hold");
                        Note("restrained=" + restraint.IsRestrained + " ties left=" + _ctx.Equipment.CableTieCount(_meId));
                        Check(restraint.IsRestrained, "케이블타이로 묶인다");
                        Check(_ctx.Equipment.CableTieCount(_meId) == tiesBefore - 1, "케이블타이가 하나 소모된다 (" + tiesBefore + "→" + _ctx.Equipment.CableTieCount(_meId) + ")");
                    }
                }
            }

            Note("done, failures=" + _failures.Count);
            if (_client != null) { _client.Shutdown(); }
            NUnit.Framework.Assert.That(_failures, Is.Empty, string.Join("\n", _failures));
        }
    }
}
