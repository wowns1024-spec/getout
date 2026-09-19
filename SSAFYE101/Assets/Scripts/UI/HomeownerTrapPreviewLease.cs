using GetOut.Interaction;
using UnityEngine;

namespace GetOut.UI
{
    /// <summary>실제로 대체할 수 있는 동안만 임시 원반 억제를 보유한다.</summary>
    [DisallowMultipleComponent]
    public sealed class HomeownerTrapPreviewLease : MonoBehaviour
    {
        private int? _scene;
        private bool _owns;

        public void Initialize(int sceneHandle)
        {
            if (_scene.HasValue || gameObject.scene.handle != sceneHandle)
                throw new System.InvalidOperationException("미리보기 억제 씬 수명 불일치");
            enabled = false;
            _scene = sceneHandle;
        }

        private void OnEnable()
        {
            if (!_scene.HasValue) return;
            TrapPreviewFeed.SuppressPlaceholder(_scene.Value, true);
            _owns = true;
        }

        private void OnDisable()
        {
            if (!_owns) return;
            TrapPreviewFeed.SuppressPlaceholder(_scene.Value, false);
            _owns = false;
        }
    }
}
