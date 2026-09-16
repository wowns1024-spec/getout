using UnityEngine;
using UnityEngine.UI;
using static GetOut.UI.PersonalStatusHudElements;

namespace GetOut.UI
{
    /// <summary>승인 시안 기준 주변 효과. 월드 전용 프레임은 렌더 어댑터에서 명시적으로 공급한다.</summary>
    public sealed class PersonalStatusVfxView : MonoBehaviour
    {
        private PersonalStatusEffect _effect;
        private PersonalStatusEffect _backdropEffect;
        private bool _reduced;
        private double _started, _fadeOutStarted = -1;
        private RawImage _backdrop;
        private Material _material;
        private Material _blurMaterial;
        private RenderTexture _blurA, _blurB;
        private Texture _worldFrame;
        private RectTransform _sleep, _taser, _knockdown, _bound;
        private RectTransform _zLeft, _zRight;
        private CanvasGroup _electricAccent;
        private RectTransform _impact;
        public bool BlurAvailable => _worldFrame != null && _material != null && _material.shader.isSupported && _blurMaterial != null && _blurMaterial.shader.isSupported;
        public bool BackdropVisible => _backdrop != null && _backdrop.gameObject.activeSelf;
        public PersonalStatusEffect DisplayedEffect => _effect;
        private void Awake() => Build();
        private void OnDisable() { _effect = _backdropEffect = PersonalStatusEffect.Normal; _fadeOutStarted = -1; HideAll(); }
        private void OnDestroy()
        {
            if (_material != null) Destroy(_material); if (_blurMaterial != null) Destroy(_blurMaterial);
            ReleaseBlur();
        }
        /// <summary>프레임의 수명·갱신은 공급자 책임. HUD가 이미 합성된 프레임은 받지 않는다.</summary>
        public void SetWorldFrame(Texture worldOnlyFrame)
        {
            _worldFrame = worldOnlyFrame;
            bool blur = BlurAvailable && _backdropEffect == PersonalStatusEffect.Sleep;
            if (blur)
            {
                int width = Mathf.Max(8, _worldFrame.width / 4), height = Mathf.Max(8, _worldFrame.height / 4);
                if (_blurA == null || _blurA.width != width || _blurA.height != height)
                {
                    ReleaseBlur(); _blurA = Buffer(width, height); _blurB = Buffer(width, height);
                }
                var previous = RenderTexture.active;
                try
                {
                    Graphics.Blit(_worldFrame, _blurA);
                    Graphics.Blit(_blurA, _blurB, _blurMaterial, 0);
                    Graphics.Blit(_blurB, _blurA, _blurMaterial, 1);
                }
                finally { RenderTexture.active = previous; }
            }
            if (_backdrop != null) _backdrop.texture = blur ? _blurA : Texture2D.blackTexture;
            if (_material != null) _material.SetFloat("_HasWorld", blur ? 1 : 0);
        }
        private static RenderTexture Buffer(int width, int height)
        {
            var rt = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32)
            { name = "PersonalStatusBlur", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            rt.Create(); return rt;
        }
        private void ReleaseBlur()
        {
            if (_blurA != null) { _blurA.Release(); Destroy(_blurA); }
            if (_blurB != null) { _blurB.Release(); Destroy(_blurB); }
            _blurA = _blurB = null;
        }
        public void SetEffect(PersonalStatusEffect effect, bool reduced)
        {
            Build(); _reduced = reduced;
            if (_effect == effect)
            {
                if (reduced && effect == PersonalStatusEffect.Normal) { _fadeOutStarted = -1; _backdropEffect = effect; UpdateBackdrop(); }
                return;
            }
            var previous = _effect; _effect = effect; _started = Time.unscaledTimeAsDouble;
            // 상위 상태 전환에서는 이전 VFX가 겹치지 않는다. 일반 수면 해제만 180ms 퇴장한다.
            _fadeOutStarted = !reduced && effect == PersonalStatusEffect.Normal && previous == PersonalStatusEffect.Sleep ? _started : -1;
            if (_fadeOutStarted < 0) _backdropEffect = effect;
            _sleep.gameObject.SetActive(effect == PersonalStatusEffect.Sleep);
            _taser.gameObject.SetActive(effect == PersonalStatusEffect.Taser);
            _knockdown.gameObject.SetActive(effect == PersonalStatusEffect.Knockdown);
            _bound.gameObject.SetActive(effect == PersonalStatusEffect.Bound);
            if (_worldFrame != null) SetWorldFrame(_worldFrame);
            UpdateBackdrop();
        }
        private void LateUpdate()
        {
            UpdateBackdrop();
            float age = Mathf.Max(0, (float)(Time.unscaledTimeAsDouble - _started));
            _zLeft.anchoredPosition = new Vector2(64, _reduced ? 0 : (1 - Mathf.Cos(age * Mathf.PI * 2 / 1.8f)) * 3);
            _zRight.anchoredPosition = new Vector2(-64, _reduced ? 0 : (1 - Mathf.Cos((age + .45f) * Mathf.PI * 2 / 1.8f)) * 3);
            _electricAccent.alpha = _reduced || age >= .3f ? .6f : age <= .12f ? 1 : Mathf.Lerp(1, .6f, (age - .12f) / .18f);
            _impact.gameObject.SetActive(_effect == PersonalStatusEffect.Knockdown && !_reduced && age < .16f);
            _bound.anchoredPosition = new Vector2(0, _reduced ? 0 : -8 * (1 - Mathf.Clamp01(age / .18f)));
        }
        private void UpdateBackdrop()
        {
            if (_backdrop == null) return;
            float age = Mathf.Max(0, (float)(Time.unscaledTimeAsDouble - _started));
            float alpha = _reduced || _backdropEffect != PersonalStatusEffect.Sleep ? 1 : Mathf.Clamp01(age / .24f);
            if (_fadeOutStarted >= 0)
            {
                alpha = 1 - Mathf.Clamp01((float)(Time.unscaledTimeAsDouble - _fadeOutStarted) / .18f);
                if (alpha == 0) { _fadeOutStarted = -1; _backdropEffect = PersonalStatusEffect.Normal; }
            }
            bool active = _backdropEffect == PersonalStatusEffect.Sleep || _backdropEffect == PersonalStatusEffect.Knockdown;
            _backdrop.gameObject.SetActive(active && _material != null && _material.shader.isSupported);
            if (_material != null)
            {
                _material.SetFloat("_Effect", _backdropEffect == PersonalStatusEffect.Sleep ? 1 : 2);
                _material.SetFloat("_HasWorld", BlurAvailable && _blurA != null ? 1 : 0);
                _material.SetFloat("_Intensity", alpha);
            }
        }
        private void HideAll()
        {
            if (_sleep == null) return;
            _sleep.gameObject.SetActive(false); _taser.gameObject.SetActive(false);
            _knockdown.gameObject.SetActive(false); _bound.gameObject.SetActive(false);
            _backdrop.gameObject.SetActive(false);
        }
        private RectTransform Layer(string name) { var r = Rect(name, transform); Stretch(r); return r; }
        private RectTransform Edge(Transform parent, string name, string resource, Vector2 anchor, Vector2 position, Vector2 size, bool flip = false)
        {
            var image = Icon(name, parent, resource); var r = image.rectTransform;
            r.anchorMin = r.anchorMax = r.pivot = anchor; r.anchoredPosition = position; r.sizeDelta = size;
            if (flip) image.uvRect = new Rect(1, 0, -1, 1);
            return r;
        }
        private void Build()
        {
            if (_backdrop != null) return;
            _backdrop = Icon("StatusWorldBackdrop", transform, ""); Stretch(_backdrop.rectTransform);
            _backdrop.texture = Texture2D.blackTexture;
            var shader = Resources.Load<Shader>("UI/Icons/PersonalStatusBackdrop");
            if (shader != null) { _material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave }; _backdrop.material = _material; }
            var blurShader = Resources.Load<Shader>("UI/Icons/PersonalStatusBlur");
            if (blurShader != null) _blurMaterial = new Material(blurShader) { hideFlags = HideFlags.HideAndDontSave };
            _sleep = Layer("SleepEdgeVfx"); _taser = Layer("TaserEdgeVfx");
            _knockdown = Layer("KnockdownEdgeVfx"); _bound = Layer("BoundEdgeVfx");
            _zLeft = Edge(_sleep, "SleepZLeft", "status-vfx-sleep-z", new Vector2(0, .3f), new Vector2(64, 0), new Vector2(56, 84));
            _zRight = Edge(_sleep, "SleepZRight", "status-vfx-sleep-z", new Vector2(1, .4f), new Vector2(-64, 0), new Vector2(56, 84));
            _electricAccent = _taser.gameObject.AddComponent<CanvasGroup>();
            Edge(_taser, "ElectricLeft", "status-vfx-electric", new Vector2(0, .5f), Vector2.zero, new Vector2(84, 1080));
            Edge(_taser, "ElectricRight", "status-vfx-electric", new Vector2(1, .5f), Vector2.zero, new Vector2(84, 1080), true);
            Edge(_knockdown, "StarLeft", "status-vfx-star", new Vector2(0, .28f), new Vector2(46, 0), new Vector2(140, 72));
            Edge(_knockdown, "StarRightTop", "status-vfx-star", new Vector2(1, .8f), new Vector2(-48, 0), new Vector2(140, 72), true);
            Edge(_knockdown, "StarRightBottom", "status-vfx-star", new Vector2(1, .2f), new Vector2(-60, 0), new Vector2(84, 48), true);
            _impact = Rect("KnockdownEntryImpact", _knockdown); Stretch(_impact);
            Edge(_impact, "ImpactLeft", "status-vfx-impact", new Vector2(0, .5f), Vector2.zero, new Vector2(120, 460));
            Edge(_impact, "ImpactRight", "status-vfx-impact", new Vector2(1, .5f), Vector2.zero, new Vector2(120, 460), true);
            Edge(_bound, "CableTieLeft", "status-vfx-cable-tie", Vector2.zero, Vector2.zero, new Vector2(520, 180));
            Edge(_bound, "CableTieRight", "status-vfx-cable-tie", new Vector2(1, 0), Vector2.zero, new Vector2(520, 180), true);
            HideAll();
        }
    }
}
