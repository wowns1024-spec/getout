#if GETOUT_UI_TRAP_PEER && DEVELOPMENT_BUILD
using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using GetOut.Core;
using GetOut.Interaction;
using GetOut.Network;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GetOut.UI
{
    /// <summary>전용 개발 빌드에서 실제 릴레이·Host 장부·복제 피드·Player 커서를 관찰한다.</summary>
    [DefaultExecutionOrder(10000)]
    public sealed class TrapWheelPeerProbe : MonoBehaviour
    {
        [Serializable] private sealed class Command { public int sequence; public string action; public int actor; public string kind; public string label; }
        [Serializable] private sealed class Relay { public int actor; public bool local, authority; public string held, kind; }
        [Serializable] private sealed class LookObservation
        {
            public int actor, frame; public bool local, authority, actionEnabled;
            public float pitch, yaw, sensitivity; public Vector3 body, camera;
            public Vector2 accumulated;
        }
        [Serializable] private sealed class CameraObservation
        {
            public double time; public int frame; public bool app, focus, wheel;
            public Vector2 mouseTotal; public LookObservation look;
        }
        [Serializable] private sealed class PlacedObservation
        { public int id; public string kind, state; public float remaining; public bool own; public Vector3 position; }
        [Serializable] private sealed class SceneState
        {
            public int scene; public bool loadoutShown, previewShown, suppressed, wheel, focus;
            public int total; public string selected;
        }
        [Serializable] private sealed class PreviewState
        {
            public bool shown, valid, frontOnly, displayed, placeholderVisible;
            public string kind, reason, surface; public int frame, captureCount;
            public float radius, distance, badgePixels, poseError, centerError, radiusError, clipError;
            public Vector3 position, center, normal; public Vector4 clipPlane;
        }
        [Serializable] private sealed class State
        {
            public int peer, pid, sequence, actor, scene, requests, total, candidate, selectedIndex;
            public double time; public bool ready, shown, wheel, menu, focus, app, cursorVisible, g, esc;
            public string phase, role, selected, cursor, result, error;
            public Vector3 position, look; public Vector2 pointer; public Relay[] relays;
            public int runtimes, runtimeId, previewViews, previewId, languageSubscribers, unloadSubscribers, viewSubscribers;
            public bool previewVisible, previewFeedShown, suppressed;
            public SceneState[] knownScenes; public PreviewState preview;
            public string workKind, workOutcome, hudWorkState, hudAction;
            public int workSequence, armingMarkers, workSubscribers;
            public float workProgress, hudWorkProgress;
            public LookObservation[] looks;
            public Vector2 mouseTotal;
            public PlacedObservation[] placed;
        }
        private Vector2 _mouseTotal;
        private MonoBehaviour _lookLocal;
        private string _directory, _result = "", _error = "", _signature;
        private int _peer, _sequence, _requests; private double _next;
        private readonly HashSet<int> _knownScenes = new();
        private bool _previewMonitor; private string _previewKey; private int _previewStable, _previewCaptures;
        private string _workSignature;
        private int _workCapture;
        private readonly HashSet<string> _capturedPreviews = new();
        private double _nextPreviewCapture;
        [Serializable] private sealed class SwapFrame
        {
            public int frame, stage, stageFrame, scene, uiRenderers;
            public bool expectedUi, uiVisible, placeholderVisible, suppressed, feedShown, focus, pass;
        }
        [Serializable] private sealed class SwapResult
        {
            public bool pass; public int renderedFrames, transitions, firstFrameCaptures; public string error;
        }
        private HomeownerTrapPreviewView _swapView;
        private MonoBehaviour _swapPlaceholder;
        private Camera _swapCamera;
        private int _swapStage, _swapFrames, _swapTotal, _swapLastFrame, _swapStartFrame, _swapRun;
        private bool _swapOriginalEnabled;
        private double _swapDeadline;
        private string _swapPath;

        private void StartSwapCheck()
        {
            if (_swapView != null) throw new InvalidOperationException("교체 검사 실행 중");
            var local = Relays().Single(r => Read(Net(r), "HasInputAuthority") is true);
            int scene = local.gameObject.scene.handle;
            var view = FindObjectsByType<HomeownerTrapPreviewView>(FindObjectsSortMode.None).Single(v => v.gameObject.scene.handle == scene);
            if (!view.enabled || !view.IsVisible || !TrapPreviewFeed.Get(scene).IsShown || InputFocus.IsUiFocused(scene))
                throw new InvalidOperationException("표시 중인 로컬 집주인 미리보기 필요");
            var placeholder = FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Single(o =>
                o.gameObject == local.gameObject && o.GetType().FullName == "GetOut.Interaction.Network.TrapPlacementPreviewView");
            var camera = local.GetComponentsInChildren<Camera>().Where(c => c.isActiveAndEnabled).OrderByDescending(c => c.depth).First();
            _swapPath = Path.Combine(_directory, $"swap-{_peer}-{++_swapRun:00}-" + TrapLoadoutFeed.Get(scene).Selected);
            _swapView = view; _swapOriginalEnabled = view.enabled; _swapPlaceholder = placeholder; _swapCamera = camera;
            _swapStage = -1; _swapFrames = _swapTotal = 0; _swapLastFrame = -1; _swapStartFrame = Time.frameCount + 1;
            _swapDeadline = Time.realtimeSinceStartupAsDouble + 15;
            RenderPipelineManager.beginCameraRendering += ObserveSwapRender;
            _result = "UI View만 Update에서 비활성/재활성, 실제 카메라 렌더 직전 관찰 시작";
        }
        private void Update()
        {
            // 실제 입력은 읽기만 한다. 시점·액션·피어 상태를 수정하지 않는다.
            _mouseTotal += Mouse.current?.delta.ReadValue() ?? Vector2.zero;
            if (_swapPath == null) return;
            if (_swapView == null || _swapCamera == null || Time.realtimeSinceStartupAsDouble > _swapDeadline)
            { FinishSwap("뷰/카메라 소멸 또는 렌더 관찰 시간 초과"); return; }
            if (Time.frameCount < _swapStartFrame || (_swapStage >= 0 && _swapFrames < 4)) return;
            _swapStage++; _swapFrames = 0;
            // UI 소유 View만 변경한다. Interaction 컴포넌트/발행값/억제 플래그를 검사기가 직접 수정하지 않는다.
            _swapView.enabled = _swapStage % 2 == 0;
        }
        private void ObserveSwapRender(ScriptableRenderContext context, Camera camera)
        {
            if (camera != _swapCamera || _swapStage < 0 || _swapLastFrame == Time.frameCount) return;
            try
            {
                _swapLastFrame = Time.frameCount;
                int scene = _swapView.gameObject.scene.handle;
                bool ui = _swapView.IsVisible && _swapView.gameObject.activeInHierarchy;
                var renderer = Private<Renderer>(_swapPlaceholder, "_renderer");
                bool placeholder = renderer != null && renderer.enabled && renderer.gameObject.activeInHierarchy;
                bool expected = _swapStage % 2 == 0;
                var row = new SwapFrame { frame=Time.frameCount, stage=_swapStage, stageFrame=_swapFrames,
                    scene=scene, expectedUi=expected, uiVisible=ui, placeholderVisible=placeholder,
                    suppressed=TrapPreviewFeed.IsPlaceholderSuppressed(scene), feedShown=TrapPreviewFeed.Get(scene).IsShown,
                    focus=InputFocus.IsUiFocused(scene), uiRenderers=_swapView.GetComponentsInChildren<Renderer>().Count(r=>r.enabled && r.gameObject.activeInHierarchy) };
                row.pass = row.feedShown && !row.focus && row.uiVisible == expected && row.placeholderVisible != expected &&
                    row.suppressed == expected && (expected ? row.uiRenderers > 0 : row.uiRenderers == 0);
                File.AppendAllText(_swapPath + ".frames.jsonl", JsonUtility.ToJson(row) + "\n");
                if (_swapFrames == 0) ScreenCapture.CaptureScreenshot(_swapPath + $"-stage-{_swapStage}-first.png");
                _swapFrames++; _swapTotal++;
                if (!row.pass) { FinishSwap("렌더 직전 기대 표시 불일치: " + JsonUtility.ToJson(row)); return; }
                if (_swapStage == 6 && _swapFrames == 4) FinishSwap(null);
            }
            catch (Exception exception) { FinishSwap(exception.ToString()); }
        }
        private void FinishSwap(string error)
        {
            RenderPipelineManager.beginCameraRendering -= ObserveSwapRender;
            if (_swapView != null) _swapView.enabled = _swapOriginalEnabled;
            if (_swapPath != null)
            {
                File.WriteAllText(_swapPath + ".result.json", JsonUtility.ToJson(new SwapResult {
                    pass=error==null, renderedFrames=_swapTotal, transitions=Mathf.Max(0,_swapStage),
                    firstFrameCaptures=_swapStage+1, error=error }, true));
                Event("SWAP_CHECK " + (error ?? "PASS"));
            }
            _swapPath = null; _swapView = null; _swapPlaceholder = null; _swapCamera = null;
        }
        private static T Private<T>(object target, string field) => target==null?default:(T)target.GetType().GetField(field,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(target);
        // 실제 공급값과 렌더러를 읽기만 한다. 조준/판정/피드에 검사값을 쓰지 않는다.
        private PreviewState ObservePreview(int scene, HomeownerTrapLoadoutRuntime runtime, Camera camera)
        {
            var p=TrapPreviewFeed.Get(scene); var view=runtime?.PreviewView;
            var sphere=Private<Transform>(view,"_sphere"); var pose=Private<Transform>(view,"_pose");
            var material=Private<Material>(view,"_rangeMaterial"); var badge=Private<SpriteRenderer>(view,"_badge");
            var displayed=view==null?default:view.Displayed;
            var normal=displayed.SurfaceNormal.normalized;
            var planePoint=displayed.Position-normal*TrapSurfaceSide.Tolerance;
            var expected=new Vector4(normal.x,normal.y,normal.z,-Vector3.Dot(normal,planePoint));
            // 표시되기 전에는 제품 View가 클립 값을 아직 설정하지 않았다.
            var clip=material==null||view?.IsVisible!=true?Vector4.zero:material.GetVector("_ClipPlane");
            bool visible=view?.IsVisible==true;
            var state=new PreviewState { shown=p.IsShown,valid=p.IsValid,frontOnly=p.DetectionFrontOnly,displayed=visible,
                kind=p.Kind.ToString(),reason=p.Reason.ToString(),surface=p.SurfaceNormal.y>.7f?"floor":p.SurfaceNormal.y<-.7f?"ceiling":"wall",
                frame=Time.frameCount,captureCount=_previewCaptures,radius=p.DetectionRadius,position=p.Position,center=p.DetectionCenter,normal=p.SurfaceNormal,
                distance=camera==null?0:Vector3.Distance(camera.transform.position,p.Position),clipPlane=clip,
                poseError=visible?Vector3.Distance(pose.position,displayed.Position):0,
                centerError=visible?Vector3.Distance(sphere.position,displayed.DetectionCenter):0,
                radiusError=visible?Mathf.Abs(sphere.localScale.x-displayed.DetectionRadius):0,
                clipError=visible&&displayed.DetectionFrontOnly?Vector4.Distance(clip,expected):0,
                badgePixels=camera==null||badge==null||!badge.enabled||badge.sprite==null?0:Vector3.Distance(camera.WorldToScreenPoint(badge.transform.position+camera.transform.up*badge.sprite.bounds.extents.y*badge.transform.lossyScale.y),camera.WorldToScreenPoint(badge.transform.position-camera.transform.up*badge.sprite.bounds.extents.y*badge.transform.lossyScale.y)),
                placeholderVisible=FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Any(o=>o.gameObject.scene.handle==scene&&o.GetType().FullName=="GetOut.Interaction.Network.TrapPlacementPreviewView"&&Read(o,"IsGhostVisible") is true)
            };
            if (_previewMonitor && p.IsShown && visible)
            {
                string key=state.kind+"-"+state.surface+"-"+(state.valid?"valid":"blocked")+"-"+(state.distance<2?"near":"far");
                _previewStable=key==_previewKey?_previewStable+1:0; _previewKey=key;
                if (_previewStable>=3 && !_capturedPreviews.Contains(key) && _previewCaptures<36 && Time.realtimeSinceStartupAsDouble>=_nextPreviewCapture)
                {
                    _capturedPreviews.Add(key); _nextPreviewCapture=Time.realtimeSinceStartupAsDouble+1.5; _previewCaptures++;
                    string stem=Path.Combine(_directory,$"preview-{_peer}-{_previewCaptures:00}-"+key);
                    File.WriteAllText(stem+".json",JsonUtility.ToJson(state,true));
                    ScreenCapture.CaptureScreenshot(stem+".png"); Event("PREVIEW_CAPTURE "+key);
                }
            }
            return state;
        }
        // 정적 이벤트의 소비자만 읽는다. 다른 구독자를 해제하거나 피드를 비우지 않는다.
        private static int Subscribers(Type type, object target, string eventName, Type consumer)
        {
            var handlers = type.GetField(eventName, BindingFlags.Static | BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(target) as Delegate;
            return handlers?.GetInvocationList().Count(h => consumer.IsInstanceOfType(h.Target)) ?? 0;
        }
        private static SceneState SceneSnapshot(int scene)
        {
            var data = TrapLoadoutFeed.Get(scene);
            return new SceneState { scene=scene, loadoutShown=data.IsShown, total=data.TotalCount, selected=data.Selected.ToString(),
                previewShown=TrapPreviewFeed.Get(scene).IsShown, suppressed=TrapPreviewFeed.IsPlaceholderSuppressed(scene),
                wheel=TrapWheelPresentation.IsOpen(scene), focus=InputFocus.IsUiFocused(scene) };
        }
        private static object Read(object o, string name) => o?.GetType().GetProperty(name)?.GetValue(o) ?? o?.GetType().GetField(name)?.GetValue(o);
        private static LookObservation ObserveLook(MonoBehaviour relay)
        {
            var parts = relay.GetComponents<MonoBehaviour>();
            var look = parts.FirstOrDefault(p => p.GetType().FullName == "GetOut.Player.PlayerLookController");
            var adapter = parts.FirstOrDefault(p => p.GetType().FullName == "GetOut.Player.PlayerInputAdapter");
            var camera = look == null ? null : Private<Transform>(look, "cameraTransform");
            var action = adapter == null ? null : Private<InputActionReference>(adapter, "lookAction");
            var settings = adapter == null ? null : Private<object>(adapter, "settings");
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            return new LookObservation { actor=Actor(relay), frame=Time.frameCount,
                local=Read(Net(relay), "HasInputAuthority") is true, authority=Read(Net(relay), "HasStateAuthority") is true,
                pitch=look == null ? 0 : Convert.ToSingle(look.GetType().GetProperty("Pitch", flags)?.GetValue(look)),
                yaw=look == null ? 0 : Convert.ToSingle(look.GetType().GetProperty("Yaw", flags)?.GetValue(look)),
                body=relay.transform.eulerAngles, camera=camera == null ? Vector3.zero : camera.eulerAngles,
                actionEnabled=action?.action?.enabled == true, sensitivity=Convert.ToSingle(Read(settings, "Sensitivity")),
                accumulated=adapter == null ? Vector2.zero : Private<Vector2>(adapter, "lookAccumulated") };
        }
        private static object Net(MonoBehaviour o) => Read(o, "Object");
        private static int Actor(MonoBehaviour o) => Convert.ToInt32(Read(Read(Net(o), "InputAuthority"), "RawEncoded"));
        private static MonoBehaviour[] Relays() => FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)
            .Where(o => o.GetType().FullName == "GetOut.Interaction.Network.InteractionInputRelay" && Net(o) != null).ToArray();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Begin()
        {
            if (Application.isEditor || !Debug.isDebugBuild) return;
            var args = Environment.GetCommandLineArgs(); int path = Array.IndexOf(args,"-getoutPeerRun"), id = Array.IndexOf(args,"-getoutPeerId");
            if (path < 0 || id < 0 || path+1 >= args.Length || id+1 >= args.Length || !int.TryParse(args[id+1],out int peer) || peer < 0 || peer > 4) return;
            if (!Directory.Exists(args[path+1])) return;
            var root = new GameObject("DevelopmentOnly_TrapWheelPeerProbe"); DontDestroyOnLoad(root);
            var probe = root.AddComponent<TrapWheelPeerProbe>(); probe._directory = Path.GetFullPath(args[path+1]); probe._peer = peer;
            InteractionInputRequests.HoldTrapRequested += probe.Requested;
            InteractionDenialFeed.Denied += probe.Denied;
            Application.logMessageReceived += probe.Log;
            RenderPipelineManager.beginCameraRendering += probe.ObserveConcealmentRender;
        }
        private void Requested(int scene, TrapKind kind) { _requests++; Event("REQUEST scene="+scene+" kind="+kind+" count="+_requests); }
        private void Denied(int scene, InteractionDenial denial) => Event("DENIED scene="+scene+" "+denial);
        private void Log(string message,string stack,LogType type) { if(type==LogType.Error||type==LogType.Exception) { _error=message; Event("ERROR "+message); } }
        private void Event(string message) => File.AppendAllText(Path.Combine(_directory,$"trap-{_peer}.events.txt"), DateTime.UtcNow.ToString("O")+" "+message+"\n");
        private void LateUpdate()
        {
            if(Time.realtimeSinceStartupAsDouble < _next) return; _next=Time.realtimeSinceStartupAsDouble+.1;
            try { Commands(); Snapshot(); } catch(Exception ex) { _error=ex.GetType().Name+": "+ex.Message; Event(_error); }
        }
        private void Commands()
        {
            string path=Path.Combine(_directory,$"trap-{_peer}.command.json"); if(!File.Exists(path)) return;
            Command cmd; try { cmd=JsonUtility.FromJson<Command>(File.ReadAllText(path)); } catch(ArgumentException) { return; }
            if(cmd==null||cmd.sequence<=_sequence) return; _sequence=cmd.sequence; _result="";
            var services=NetworkServices.Instance;
            if(cmd.action=="role")
            {
                var lobby=services?.Lobby; if(lobby==null) throw new InvalidOperationException("로비 필요");
                var self=lobby.Players.Single(p=>p.IsSelf);
                var desired=cmd.kind=="Homeowner"?RolePreference.Homeowner:RolePreference.Thief;
                if(self.PreferredRole!=desired)
                {
                    var ui=FindObjectsByType<LobbyUiController>(FindObjectsSortMode.None).Single();
                    var method=typeof(LobbyUiController).GetMethod("HandleBackInput",BindingFlags.Instance|BindingFlags.NonPublic);
                    if(typeof(LobbyUiController).GetField("_lobbyUiMode",BindingFlags.Instance|BindingFlags.NonPublic)?.GetValue(ui) is false) method.Invoke(ui,null);
                    var button=ui.GetComponentsInChildren<Button>(false).Single(b=>b.name=="Button_Role");
                    if(!button.IsInteractable()) throw new InvalidOperationException("역할 버튼 비활성"); button.onClick.Invoke();
                }
                _result="역할 버튼 요청";
            }
            else if(cmd.action=="grant")
            {
                var relay=Relays().Single(r=>Actor(r)==cmd.actor);
                if(_peer!=0 || Read(Net(relay),"HasStateAuthority") is not true || services?.IsMatchPhaseReady!=true) throw new InvalidOperationException("경기 Host 권한 필요");
                var context=FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Single(o=>o.GetType().FullName=="GetOut.Interaction.Network.InteractionLedgerContext" && o.gameObject.scene==relay.gameObject.scene);
                var inventory=(TrapInventory)Read(context,"TrapInventory");
                foreach(var kind in new[]{TrapKind.Lego,TrapKind.Banana,TrapKind.Slime}) if(!inventory.TryStore(cmd.actor,kind)) throw new InvalidOperationException("검사 재고 지급 실패");
                _result="Host 장부 검사 재고 3종 각1 지급(획득 검증 아님)";
            }
            else if(cmd.action=="request")
            {
                var relay=Relays().Single(r=>Read(Net(r),"HasInputAuthority") is true);
                InteractionInputRequests.RequestHoldTrap(relay.gameObject.scene.handle,Enum.Parse<TrapKind>(cmd.kind));
                _result="공개 UI 요청 통로 호출(장치 입력 아님)";
            }
            else if(cmd.action=="preview-monitor") { _previewMonitor=true; _result="실제 피드·렌더 관찰 및 조건별 캡처 시작"; }
            else if(cmd.action=="arming-monitor") { _armingMonitor=true; _result="준비 상태 재질·연속 캡처 관찰 시작"; }
            else if(cmd.action=="swap-check") StartSwapCheck();
            else if(cmd.action=="capture")
            {
                if(string.IsNullOrEmpty(cmd.label)||cmd.label.Any(c=>!char.IsLetterOrDigit(c)&&c!='-')) throw new InvalidOperationException("캡처 이름 오류");
                ScreenCapture.CaptureScreenshot(Path.Combine(_directory,$"trap-{_peer}-{cmd.label}.png")); _result="캡처 예약";
            }
            Event("COMMAND "+cmd.action+" "+_result);
        }
        [Serializable] private sealed class TriggerObservation
        {
            public int peer, actor, scene, frame, placementId, owner, triggerCount;
            public double time; public string kind, armed, revealed;
            public bool authority, locked, displayed, frontOnly, colliderEnabled;
            public Vector3 position, center, normal, colliderScale, uiPosition, uiCenter;
            public Quaternion rotation;
            public float radius, uiRadius, placementElapsed;
            public Vector4 uiClipPlane;
        }
        private readonly Dictionary<int, string> _observedTraps = new();
        private bool _wasPlacementLocked;
        // 전용 개발 빌드의 읽기 전용 관찰이다. 설치는 실제 입력과 Host의 기존 판정으로만 진행한다.
        private void ObserveTriggers(int scene, MonoBehaviour local, HomeownerTrapLoadoutRuntime runtime)
        {
            if (local == null) return;
            var p = TrapPreviewFeed.Get(scene);
            if (p.IsShown && p.IsLocked)
            {
                var view = runtime?.PreviewView;
                var sphere = Private<Transform>(view, "_sphere");
                var pose = Private<Transform>(view, "_pose");
                var material = Private<Material>(view, "_rangeMaterial");
                var placement = local.GetComponents<MonoBehaviour>().FirstOrDefault(o =>
                    o.GetType().FullName == "GetOut.Interaction.Network.NetworkTrapPlacementAuthority");
                var row = new TriggerObservation { peer=_peer, actor=Actor(local), scene=scene,
                    frame=Time.frameCount, time=Time.realtimeSinceStartupAsDouble, locked=true,
                    kind=p.Kind.ToString(), position=p.Position, rotation=p.Rotation, center=p.DetectionCenter,
                    normal=p.SurfaceNormal, radius=p.DetectionRadius, frontOnly=p.DetectionFrontOnly,
                    displayed=view?.IsVisible==true, uiPosition=pose==null?Vector3.zero:pose.position,
                    uiCenter=sphere==null?Vector3.zero:sphere.position, uiRadius=sphere==null?0:sphere.localScale.x,
                    uiClipPlane=view?.IsVisible==true?material.GetVector("_ClipPlane"):Vector4.zero,
                    placementElapsed=placement==null?0:Convert.ToSingle(Read(placement,"PlacementElapsed")) };
                File.AppendAllText(Path.Combine(_directory,$"locked-{_peer}.jsonl"),JsonUtility.ToJson(row)+"\n");
                if (!_wasPlacementLocked) ScreenCapture.CaptureScreenshot(Path.Combine(_directory,$"locked-{_peer}-{Time.frameCount}-{p.Kind}.png"));
            }
            _wasPlacementLocked = p.IsShown && p.IsLocked;
            foreach (var trap in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Where(o =>
                o.gameObject.scene.handle==scene && o.GetType().FullName=="GetOut.Interaction.Network.NetworkPlacedTrapAuthority" && Net(o)!=null))
            {
                int id=Convert.ToInt32(Read(trap,"PlacementId")); if(id<=0) continue;
                string signature=Read(trap,"IsArmed")+"/"+Read(trap,"IsRevealed");
                if(_observedTraps.TryGetValue(trap.GetInstanceID(),out string previous) && previous==signature) continue;
                var triggers=trap.GetComponentsInChildren<SphereCollider>(true).Where(c=>c.isTrigger).ToArray();
                var collider=triggers.FirstOrDefault(); var scale=collider==null?Vector3.zero:collider.transform.lossyScale;
                var row=new TriggerObservation { peer=_peer, actor=Actor(local), scene=scene, frame=Time.frameCount,
                    time=Time.realtimeSinceStartupAsDouble, placementId=id, owner=Convert.ToInt32(Read(trap,"OwnerActorId")),
                    kind=Read(trap,"Kind").ToString(), armed=Read(trap,"IsArmed").ToString(), revealed=Read(trap,"IsRevealed").ToString(),
                    authority=Read(Net(trap),"HasStateAuthority") is true, position=trap.transform.position,
                    rotation=trap.transform.rotation, normal=trap.transform.up, triggerCount=triggers.Length,
                    center=collider==null?Vector3.zero:collider.transform.TransformPoint(collider.center), colliderScale=scale,
                    radius=collider==null?0:collider.radius*Mathf.Max(Mathf.Abs(scale.x),Mathf.Abs(scale.y),Mathf.Abs(scale.z)),
                    colliderEnabled=collider!=null&&collider.enabled&&collider.gameObject.activeInHierarchy };
                _observedTraps[trap.GetInstanceID()]=signature;
                File.AppendAllText(Path.Combine(_directory,$"placed-{_peer}.jsonl"),JsonUtility.ToJson(row)+"\n");
                if(!_armingMonitor && row.owner==row.actor) ScreenCapture.CaptureScreenshot(Path.Combine(_directory,$"placed-{_peer}-{id}-{Time.frameCount}.png"));
            }
        }
        [Serializable] private sealed class ArmingMaterialState
        {
            public string renderer, material, shader;
            public bool enabled, propertyBlock, hasBaseColor, hasColor, hasEmission;
            public Color baseColor, color, emission;
        }
        private bool _armingMonitor;
        private readonly Dictionary<int,double> _armingFirstSeen = new();
        private MaterialPropertyBlock _armingBlock;
        private void ObserveArmingMaterials(ConcealmentFrame row, Renderer[] renderers)
        {
            _armingBlock ??= new MaterialPropertyBlock();
            var states = new List<ArmingMaterialState>();
            foreach(var renderer in renderers)
            {
                renderer.GetPropertyBlock(_armingBlock);
                foreach(var material in renderer.sharedMaterials)
                {
                    if(material==null) continue;
                    bool baseColor=material.HasProperty("_BaseColor"), color=material.HasProperty("_Color"), emission=material.HasProperty("_EmissionColor");
                    states.Add(new ArmingMaterialState { renderer=renderer.name,material=material.name,shader=material.shader.name,
                        enabled=renderer.enabled,propertyBlock=!_armingBlock.isEmpty,hasBaseColor=baseColor,hasColor=color,hasEmission=emission,
                        baseColor=baseColor?material.GetColor("_BaseColor"):Color.clear,color=color?material.GetColor("_Color"):Color.clear,
                        emission=emission?material.GetColor("_EmissionColor"):Color.clear });
                }
            }
            row.materials=states.ToArray();
            if(!_armingFirstSeen.TryGetValue(row.placementId,out double first))
            { first=row.time; _armingFirstSeen[row.placementId]=first; }
            row.secondsSinceSeen=(float)(row.time-first);
            // 준비 구간과 활성 직후를 같은 고정 시점에서 비교할 수 있도록 짧게 연속 저장한다.
            if(row.secondsSinceSeen<=2.2f)
            {
                row.armingCapture=$"arming-{_peer}-{row.placementId}-{row.frame}.png";
                ScreenCapture.CaptureScreenshot(Path.Combine(_directory,row.armingCapture));
            }
        }
        [Serializable] private sealed class ConcealmentFrame
        {
            public int peer, scene, actor, frame, placementId, owner, rendererCount, enabledRenderers, activeRenderers;
            public double time; public string role, kind, armed, revealed;
            public bool hasView, expectedVisible, pass, inFrustum;
            public Vector3 position, cameraPosition, viewport;
            public float secondsSinceSeen; public string armingCapture; public ArmingMaterialState[] materials;
        }
        private Camera _concealmentCamera;
        private MonoBehaviour[] _concealmentTraps = Array.Empty<MonoBehaviour>();
        private int _concealmentActor, _concealmentScene, _concealmentFrame = -1;
        private string _concealmentRole;
        private readonly HashSet<string> _concealmentCaptures = new();
        // 로컬 플레이어 카메라의 실제 렌더 직전에만 관찰한다. 렌더러·상태·카메라를 변경하지 않는다.
        private void ObserveConcealmentRender(ScriptableRenderContext context, Camera camera)
        {
            if (camera != _concealmentCamera || _concealmentFrame == Time.frameCount) return;
            _concealmentFrame = Time.frameCount;
            try
            {
                var planes = GeometryUtility.CalculateFrustumPlanes(camera);
                if (_lookLocal != null)
                    File.AppendAllText(Path.Combine(_directory,$"camera-{_peer}.jsonl"), JsonUtility.ToJson(new CameraObservation {
                        time=Time.realtimeSinceStartupAsDouble, frame=Time.frameCount, app=Application.isFocused,
                        focus=InputFocus.IsUiFocused(_concealmentScene), wheel=TrapWheelPresentation.IsOpen(_concealmentScene),
                        mouseTotal=_mouseTotal, look=ObserveLook(_lookLocal) })+"\n");
                foreach(var trap in _concealmentTraps)
                {
                    if(trap==null || Net(trap)==null) continue;
                    int id=Convert.ToInt32(Read(trap,"PlacementId")); if(id<=0) continue;
                    bool armed=Read(trap,"IsArmed").ToString()=="true";
                    bool revealed=Read(trap,"IsRevealed").ToString()=="true";
                    var view=trap.GetComponents<MonoBehaviour>().FirstOrDefault(o=>o.GetType().FullName=="GetOut.Interaction.Network.PlacedTrapConcealmentView");
                    var renderers=view==null?Array.Empty<Renderer>():Private<Renderer[]>(view,"_renderers")??Array.Empty<Renderer>();
                    var live=renderers.Where(r=>r!=null).ToArray();
                    bool expected=!(_concealmentRole=="Thief" && armed && !revealed);
                    var row=new ConcealmentFrame { peer=_peer,scene=_concealmentScene,actor=_concealmentActor,frame=Time.frameCount,
                        time=Time.realtimeSinceStartupAsDouble,placementId=id,owner=Convert.ToInt32(Read(trap,"OwnerActorId")),
                        role=_concealmentRole,kind=Read(trap,"Kind").ToString(),armed=armed.ToString(),revealed=revealed.ToString(),
                        hasView=view!=null&&view.isActiveAndEnabled,expectedVisible=expected,rendererCount=live.Length,
                        enabledRenderers=live.Count(r=>r.enabled),activeRenderers=live.Count(r=>r.enabled&&r.gameObject.activeInHierarchy),
                        inFrustum=live.Any(r=>GeometryUtility.TestPlanesAABB(planes,r.bounds)),position=trap.transform.position,
                        cameraPosition=camera.transform.position,viewport=camera.WorldToViewportPoint(trap.transform.position) };
                    row.pass=row.hasView&&row.rendererCount>0&&row.enabledRenderers==(expected?row.rendererCount:0);
                    if(_armingMonitor) ObserveArmingMaterials(row,live);
                    File.AppendAllText(Path.Combine(_directory,$"concealment-{_peer}.jsonl"),JsonUtility.ToJson(row)+"\n");
                    string key=id+"-"+(armed?"armed":"preparing")+"-"+(revealed?"revealed":"untriggered")+"-"+(expected?"visible":"hidden");
                    // 시야 밖 화면은 시각 증거가 아니므로 처음 시야에 들어왔을 때 저장한다.
                    if(!_armingMonitor && row.inFrustum && _concealmentCaptures.Add(key))
                    {
                        string path=Path.Combine(_directory,$"concealment-{_peer}-"+key);
                        File.WriteAllText(path+".json",JsonUtility.ToJson(row,true));
                        ScreenCapture.CaptureScreenshot(path+".png");
                    }
                }
            }
            catch(Exception exception) { _error=exception.ToString(); Event("CONCEALMENT_ERROR "+_error); }
        }
        private void Snapshot()
        {
            var services=NetworkServices.Instance; var relays=Relays(); var local=relays.SingleOrDefault(r=>Read(Net(r),"HasInputAuthority") is true);
            int scene=local==null?-1:local.gameObject.scene.handle;
            var runtime=FindObjectsByType<HomeownerTrapLoadoutRuntime>(FindObjectsSortMode.None).SingleOrDefault(r=>r.gameObject.scene.handle==scene);
            var menu=FindObjectsByType<InGameMenuRuntime>(FindObjectsSortMode.None).SingleOrDefault(r=>r.gameObject.scene.handle==scene);
            if (scene != -1) _knownScenes.Add(scene);
            var runtimes=FindObjectsByType<HomeownerTrapLoadoutRuntime>(FindObjectsSortMode.None);
            var previews=FindObjectsByType<HomeownerTrapPreviewView>(FindObjectsSortMode.None);
            var source=runtime==null?null:typeof(HomeownerTrapLoadoutRuntime).GetField("_source",BindingFlags.Instance|BindingFlags.NonPublic)?.GetValue(runtime);
            var feed=TrapLoadoutFeed.Get(scene); var hud=runtime?.CurrentSnapshot;
            var work=TrapWorkFeed.Get(scene);
            var camera=local?.GetComponentsInChildren<Camera>().FirstOrDefault(c=>c.enabled);
            var state=new State {
                looks=relays.Select(ObserveLook).ToArray(), mouseTotal=_mouseTotal,
                placed=PlacedTrapsFeed.Get(scene).Select(t=>new PlacedObservation { id=t.PlacementId,
                    kind=t.Kind.ToString(),state=t.State.ToString(),remaining=t.ArmingRemainingSeconds,own=t.IsOwn,position=t.Position }).ToArray(),
                peer=_peer,pid=System.Diagnostics.Process.GetCurrentProcess().Id,sequence=_sequence,time=Time.realtimeSinceStartupAsDouble,
                workKind=work.Kind.ToString(),workOutcome=work.LastResult.HasValue?work.LastResult.Outcome.ToString():"None",
                workSequence=work.LastResult.Sequence,workProgress=work.Progress01,hudWorkProgress=hud?.DisplayProgress??-1,
                hudWorkState=hud?.State.ToString(),hudAction=hud?.ActionLabel,
                armingMarkers=FindObjectsByType<TrapArmingView>(FindObjectsSortMode.None).Where(v=>v.gameObject.scene.handle==scene).Sum(v=>v.VisibleCount),
                workSubscribers=Subscribers(typeof(TrapWorkFeed),null,"Completed",typeof(TrapWorkPresentation)),
                actor=local==null?0:Actor(local),scene=scene,ready=services?.IsMatchPhaseReady==true,phase=services?.CurrentMatchPhase.ToString(),
                role=services?.MatchParticipants.FirstOrDefault(p=>p.IsSelf).Role.ToString(),shown=feed.IsShown,total=feed.TotalCount,selected=feed.Selected.ToString(),
                selectedIndex=hud?.SelectedIndex??-1,wheel=runtime?.View.WheelVisible==true,candidate=hud?.CandidateIndex??-1,
                menu=menu?.View.IsOpen==true,focus=InputFocus.IsUiFocused(scene),app=Application.isFocused,cursor=Cursor.lockState.ToString(),cursorVisible=Cursor.visible,
                position=local==null?Vector3.zero:local.transform.position,look=camera==null?Vector3.zero:camera.transform.eulerAngles,
                pointer=Mouse.current?.position.ReadValue()??Vector2.zero,g=Keyboard.current?.gKey.isPressed==true,esc=Keyboard.current?.escapeKey.isPressed==true,
                runtimes=runtimes.Length, runtimeId=runtime==null?0:runtime.GetInstanceID(), previewViews=previews.Length,
                previewId=runtime?.PreviewView==null?0:runtime.PreviewView.GetInstanceID(), previewVisible=runtime?.PreviewView?.IsVisible==true,
                previewFeedShown=TrapPreviewFeed.Get(scene).IsShown, suppressed=TrapPreviewFeed.IsPlaceholderSuppressed(scene),
                languageSubscribers=Subscribers(typeof(UiLanguage),null,"Changed",typeof(HomeownerTrapLoadoutRuntime)),
                unloadSubscribers=Subscribers(typeof(SceneManager),null,"sceneUnloaded",typeof(HomeownerTrapLoadoutRuntime)),
                viewSubscribers=source==null?0:Subscribers(typeof(HomeownerTrapLoadoutSource),source,"Changed",typeof(HomeownerTrapHudView)),
                knownScenes=_knownScenes.Select(SceneSnapshot).ToArray(),preview=ObservePreview(scene,runtime,camera),
                requests=_requests,result=_result,error=_error,relays=relays.Select(r=>new Relay{actor=Actor(r),local=Read(Net(r),"HasInputAuthority") is true,
                    authority=Read(Net(r),"HasStateAuthority") is true,held=Read(r,"HeldSlot")?.ToString(),kind=Read(r,"HeldTrapKind")?.ToString()}).ToArray()
            };
            _lookLocal=local;
            _concealmentCamera=camera; _concealmentScene=scene; _concealmentActor=state.actor; _concealmentRole=state.role;
            _concealmentTraps=FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Where(o=>o.gameObject.scene.handle==scene &&
                o.GetType().FullName=="GetOut.Interaction.Network.NetworkPlacedTrapAuthority" && Net(o)!=null).ToArray();
            ObserveTriggers(scene,local,runtime);
            string json=JsonUtility.ToJson(state); File.WriteAllText(Path.Combine(_directory,$"trap-{_peer}.state.json"),json);
            File.AppendAllText(Path.Combine(_directory,$"trap-{_peer}.work.jsonl"),json+"\n");
            string workSignature=$"{state.workKind}/{state.workSequence}/{state.hudWorkState}/{state.armingMarkers}";
            if(workSignature!=_workSignature)
            {
                _workSignature=workSignature;
                if(camera!=null && (work.IsWorking || work.LastResult.HasValue || state.armingMarkers>0))
                    ScreenCapture.CaptureScreenshot(Path.Combine(_directory,$"trap-{_peer}-work-{++_workCapture}.png"));
            }
            string signature=$"{state.ready}/{state.role}/{state.selected}/{state.total}/{state.wheel}/{state.candidate}/{state.menu}/{state.focus}/{state.app}/{state.cursor}/{state.g}/{state.requests}/{state.runtimeId}/{state.previewVisible}/{state.previewFeedShown}/{state.suppressed}/{state.languageSubscribers}/{state.unloadSubscribers}";
            signature+=$"/{state.preview.kind}/{state.preview.surface}/{state.preview.valid}/{state.preview.placeholderVisible}";
            if(signature!=_signature) { _signature=signature; Event("STATE "+json); }
        }
        private void OnDestroy() { RenderPipelineManager.beginCameraRendering -= ObserveConcealmentRender; if (_swapPath != null) FinishSwap("검사기 종료"); InteractionInputRequests.HoldTrapRequested-=Requested; InteractionDenialFeed.Denied-=Denied; Application.logMessageReceived-=Log; }
    }
}
#endif

