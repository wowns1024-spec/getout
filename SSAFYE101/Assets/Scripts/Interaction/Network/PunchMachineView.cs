using Fusion;
using UnityEngine;

namespace GetOut.Interaction.Network
{
    // 주먹 기계 표시 — X자 링크를 펴고 접는다.
    //
    // 판정은 NetworkPlacedTrapAuthority가 하고 이 클래스는 읽기만 한다(SafeOpenView와 같은 문법).
    //
    // 발동은 복제된 <b>TriggerCount의 증가</b>로 안다. 예전에는 IsRevealed의 상승 에지로 읽었는데
    // 그 값은 "한 번이라도 터졌다"의 한 방향 래치라 <b>두 번째 발동부터 연출이 안 나왔다</b> —
    // 주먹은 재무장 0.9초로 계속 다시 때리는 종류라 첫 타격만 보이고 그 뒤로는 조용히 밀리기만
    // 했다(2026-09-13 플레이에서 "주먹 연출이 안 보인다"로 드러났다). 밀가루 구름 뷰가 같은 이유로
    // 이미 TriggerCount를 쓰고 있다.
    //
    // <b>애니메이션 클립을 쓰지 않는다.</b> 링크의 자세는 바 각도 θ 하나에서 전부 나온다 —
    // 마디 간격도, 바 회전도, 끝점 위치도 그 값의 함수다. 클립으로 구우면 마디 수나 바 길이를
    // 바꿀 때마다 다시 구워야 하는데, 계산은 그 값들을 그대로 읽는다.
    //
    //   길이(θ) = 마디 수 × 바 길이 × cos θ
    //   높이(θ) = 바 길이 × sin θ ÷ 2
    //
    // 접힘 θ가 크고(84°) 펼침 θ가 작다(50.5°). 시간 곡선은 거리에 걸고 θ는 거기서 역산하므로,
    // 거리가 easeOutExpo로 움직이면 θ는 자동으로 비선형이 된다 — 처음에 확 펴지고 끝에서 멎는다.
    [RequireComponent(typeof(NetworkPlacedTrapAuthority))]
    public sealed class PunchMachineView : NetworkBehaviour
    {
        // 아트 프리팹의 구조 — 비워두면 이름으로 찾는다.
        [SerializeField] private Transform _linkage;   // Seg0..n과 Tip을 자식으로 갖는 묶음
        [SerializeField] private string _segmentPrefix = "Seg";
        [SerializeField] private string _tipName = "Tip";

        // 아트가 만들어진 값 — 바 길이와 마디 수. 프리팹과 어긋나면 링크가 끊어져 보인다.
        [SerializeField] private float _barLength = 0.16f;
        [SerializeField] private int _segmentCount = 4;
        [SerializeField] private float _foldedDegrees = 84f;
        [SerializeField] private float _extendedDegrees = 50.5f;

        // 연출 구간 — 합이 곧 최소 재발동 간격이다.
        [SerializeField] private float _anticipateSeconds = 0.08f;
        [SerializeField] private float _strikeSeconds = 0.08f;
        [SerializeField] private float _holdSeconds = 0.14f;
        [SerializeField] private float _returnSeconds = 0.45f;
        // 예비 동작에서 더 접히는 양(m). 만화적 타격감의 최소치이면서 사람이 보고 피할 수 있는
        // 시간(약 0.25초)보다 짧다 — 연출은 과장하되 회피 창은 열지 않는다.
        [SerializeField] private float _anticipateMeters = 0.04f;

        private NetworkPlacedTrapAuthority _trap;
        private Transform[] _segments;
        private Transform _tip;
        private int _seenTriggerCount;
        private float _elapsed = -1f;   // 음수 = 재생 중이 아님

        private float FoldedLength => _segmentCount * _barLength * Mathf.Cos(_foldedDegrees * Mathf.Deg2Rad);
        private float ExtendedLength => _segmentCount * _barLength * Mathf.Cos(_extendedDegrees * Mathf.Deg2Rad);

        public override void Spawned()
        {
            _trap = GetComponent<NetworkPlacedTrapAuthority>();
            if (_linkage == null)
            {
                _linkage = FindByName(transform, "Linkage");
            }
            CollectParts();
            _seenTriggerCount = _trap.TriggerCount;
            ApplyLength(FoldedLength);
        }

        private void CollectParts()
        {
            if (_linkage == null)
            {
                return;
            }
            var segs = new System.Collections.Generic.List<Transform>();
            foreach (Transform child in _linkage)
            {
                if (child.name == _tipName)
                {
                    _tip = child;
                }
                else if (child.name.StartsWith(_segmentPrefix))
                {
                    segs.Add(child);
                }
            }
            // 이름 순서가 곧 마디 순서다(Seg0, Seg1, ...) — 계층 순서에 기대지 않는다.
            segs.Sort(delegate (Transform a, Transform b) { return string.CompareOrdinal(a.name, b.name); });
            _segments = segs.ToArray();
            if (_segments.Length != _segmentCount)
            {
                Debug.LogWarning($"[PunchMachineView] 마디 수가 설정({_segmentCount})과 다르다({_segments.Length}) — 링크가 끊어져 보인다");
            }
        }

        public override void Render()
        {
            if (_trap == null || _linkage == null)
            {
                return;
            }
            // 발동의 상승 에지에서 한 번 시작한다. 이미 재생 중이면 다시 시작하지 않는다 —
            // 연출이 끝나기 전에 다음 보고가 와도 팔이 되감기지 않는다.
            //
            // <b>오른 것만 센다.</b> 「달라졌다」로 보면 안 된다 — 복제된 값은 한 프레임 옛 상태로
            // 흔들릴 수 있고, 그러면 1 → 0 → 1 을 오가며 팔이 <b>끝없이</b> 나간다(사용자 지적
            // 2026-09-21 "주먹 계속 나가던데"). 기준값은 오를 때만 올린다 — 내려간 값은 옛 상태이니
            // 무시한다. 그러면 발동 한 번이 연출 한 번이고, 재생 중에 온 다음 발동은 버린다(팔이
            // 되감기는 것보다 낫다).
            int triggerCount = _trap.TriggerCount;
            if (triggerCount > _seenTriggerCount)
            {
                _seenTriggerCount = triggerCount;
                if (_elapsed < 0f)
                {
                    _elapsed = 0f;
                }
            }

            if (_elapsed < 0f)
            {
                return;
            }
            _elapsed += Time.deltaTime;
            float total = _anticipateSeconds + _strikeSeconds + _holdSeconds + _returnSeconds;
            if (_elapsed >= total)
            {
                _elapsed = -1f;
                ApplyLength(FoldedLength);
                return;
            }
            ApplyLength(LengthAt(_elapsed));
        }

        // 시간 → 링크 길이(m). 거리에 곡선을 걸고 각도는 거기서 역산한다.
        private float LengthAt(float t)
        {
            float folded = FoldedLength;
            float extended = ExtendedLength;
            if (t < _anticipateSeconds)
            {
                // 예비 — 뒤로 조금 더 접힌다. 접힘보다 짧아질 수 있으므로 음수 길이를 막는다.
                float u = _anticipateSeconds > 0f ? t / _anticipateSeconds : 1f;
                return Mathf.Max(0.001f, folded - _anticipateMeters * EaseInOutSine(u));
            }
            t -= _anticipateSeconds;
            if (t < _strikeSeconds)
            {
                // 타격 — 초반에 거의 다 간다. 등속이면 기계 팔이 아니라 미닫이문으로 보인다.
                float u = _strikeSeconds > 0f ? t / _strikeSeconds : 1f;
                float from = Mathf.Max(0.001f, folded - _anticipateMeters);
                return Mathf.Lerp(from, extended, EaseOutExpo(u));
            }
            t -= _strikeSeconds;
            if (t < _holdSeconds)
            {
                // 정지 — 때린 자세를 보여주는 시간. 함정이 도둑에게 숨겨져 있으므로
                // 이 구간이 정체가 드러나는 유일한 순간이다.
                return extended;
            }
            t -= _holdSeconds;
            // 복귀 — 타격의 다섯 배 이상 느리게. 빠르게 접으면 두 번 때린 것처럼 보인다.
            float r = _returnSeconds > 0f ? Mathf.Clamp01(t / _returnSeconds) : 1f;
            return Mathf.Lerp(extended, folded, EaseInOutSine(r));
        }

        private static float EaseOutExpo(float x) => x >= 1f ? 1f : 1f - Mathf.Pow(2f, -10f * x);
        private static float EaseInOutSine(float x) => -(Mathf.Cos(Mathf.PI * Mathf.Clamp01(x)) - 1f) * 0.5f;

        // 길이 하나로 마디 간격·바 회전·끝점을 전부 다시 놓는다.
        private void ApplyLength(float length)
        {
            if (_segments == null || _segments.Length == 0)
            {
                return;
            }
            float span = _segmentCount * _barLength;
            float cos = span > 0f ? Mathf.Clamp(length / span, -1f, 1f) : 1f;
            float theta = Mathf.Acos(cos);
            float degrees = theta * Mathf.Rad2Deg;
            float pitch = _barLength * Mathf.Cos(theta);
            float half = _barLength * Mathf.Sin(theta) * 0.5f;

            for (int i = 0; i < _segments.Length; i++)
            {
                Transform seg = _segments[i];
                seg.localPosition = new Vector3(0f, 0f, i * pitch);
                foreach (Transform part in seg)
                {
                    if (part.name == "BarA")
                    {
                        part.localPosition = new Vector3(0f, 0f, pitch * 0.5f);
                        part.localEulerAngles = new Vector3(degrees, 0f, 0f);
                    }
                    else if (part.name == "BarB")
                    {
                        part.localPosition = new Vector3(0f, 0f, pitch * 0.5f);
                        part.localEulerAngles = new Vector3(-degrees, 0f, 0f);
                    }
                    else if (part.name == "PinTop")
                    {
                        part.localPosition = new Vector3(0f, half, 0f);
                    }
                    else if (part.name == "PinBot")
                    {
                        part.localPosition = new Vector3(0f, -half, 0f);
                    }
                }
            }
            if (_tip != null)
            {
                _tip.localPosition = new Vector3(0f, 0f, _segments.Length * pitch);
                foreach (Transform part in _tip)
                {
                    if (part.name == "PinTipTop")
                    {
                        part.localPosition = new Vector3(0f, half, 0f);
                    }
                    else if (part.name == "PinTipBot")
                    {
                        part.localPosition = new Vector3(0f, -half, 0f);
                    }
                }
            }
        }

        private static Transform FindByName(Transform root, string name)
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(includeInactive: true))
            {
                if (child.name == name)
                {
                    return child;
                }
            }
            return null;
        }
    }
}
