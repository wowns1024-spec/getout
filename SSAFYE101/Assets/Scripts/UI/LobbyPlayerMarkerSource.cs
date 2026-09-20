using System.Collections.Generic;
using Fusion;
using GetOut.Network;
using UnityEngine;

namespace GetOut.UI
{
    /// <summary>마커가 읽는 로컬 표시 정보. 네트워크 상태나 이동을 변경하지 않는다.</summary>
    public interface ILobbyPlayerMarkerSource
    {
        Camera ViewCamera { get; }
        bool TryGetHeadPosition(PlayerId player, out Vector3 position);
        void Clear();
    }

    /// <summary>Fusion 조회는 이 어댑터에 한정한다. 전역 Camera.main으로 다른 피어를 선택하지 않는다.</summary>
    internal sealed class LobbyPlayerMarkerSource : ILobbyPlayerMarkerSource
    {
        private readonly GameObject _owner;
        private readonly Camera _environmentCamera;
        private readonly Dictionary<PlayerId, HeadAnchor> _anchors = new();
        private NetworkRunner _runner;
        private NetworkObject _localAvatar;
        private Camera _camera;

        public LobbyPlayerMarkerSource(GameObject owner, Camera environmentCamera)
        {
            _owner = owner;
            _environmentCamera = environmentCamera;
        }

        public Camera ViewCamera
        {
            get
            {
                var runner = NetworkRunner.GetRunnerForGameObject(_owner);
                if (runner != _runner)
                {
                    Clear();
                    _runner = runner;
                }
                if (_runner == null || !_runner.IsRunning) return null;
                _runner.TryGetPlayerObject(_runner.LocalPlayer, out NetworkObject avatar);
                if (avatar != _localAvatar || _camera == null || !_camera.isActiveAndEnabled)
                {
                    _localAvatar = avatar;
                    _camera = null;
                    if (avatar != null)
                    {
                        foreach (Camera candidate in avatar.GetComponentsInChildren<Camera>())
                        {
                            if (candidate.isActiveAndEnabled &&
                                (_camera == null || candidate.depth > _camera.depth)) _camera = candidate;
                        }
                    }
                }
                return _camera != null ? _camera :
                    _environmentCamera != null && _environmentCamera.isActiveAndEnabled ? _environmentCamera : null;
            }
        }

        public bool TryGetHeadPosition(PlayerId player, out Vector3 position)
        {
            position = default;
            if (!player.IsValid || _runner == null || !_runner.IsRunning ||
                !_runner.TryGetPlayerObject(PlayerRef.FromRaw(player.Value), out NetworkObject avatar) ||
                avatar == null || !avatar.gameObject.activeInHierarchy)
            {
                _anchors.Remove(player);
                return false;
            }
            if (!_anchors.TryGetValue(player, out HeadAnchor anchor) || anchor.Avatar != avatar)
            {
                anchor = new HeadAnchor(avatar);
                _anchors[player] = anchor;
            }
            return anchor.TryGetPosition(out position);
        }

        public void Clear()
        {
            _anchors.Clear();
            _runner = null;
            _localAvatar = null;
            _camera = null;
        }

        private sealed class HeadAnchor
        {
            public readonly NetworkObject Avatar;
            private readonly Transform _head;
            private readonly CharacterController _capsule;
            private readonly Renderer[] _renderers;

            public HeadAnchor(NetworkObject avatar)
            {
                Avatar = avatar;
                Animator animator = avatar.GetComponentInChildren<Animator>();
                if (animator != null && animator.isHuman) _head = animator.GetBoneTransform(HumanBodyBones.Head);
                _capsule = avatar.GetComponent<CharacterController>();
                _renderers = avatar.GetComponentsInChildren<Renderer>();
            }

            public bool TryGetPosition(out Vector3 position)
            {
                // 머리 본이 없는 현재 캡슐도 실제 상단을 쓴다. 루트가 발밑이라고 가정하지 않는다.
                if (_head != null) position = _head.position + Vector3.up * 0.25f;
                else if (_capsule != null && _capsule.enabled)
                    position = _capsule.bounds.center + Vector3.up * (_capsule.bounds.extents.y + 0.2f);
                else
                {
                    Bounds bounds = default;
                    bool found = false;
                    foreach (Renderer renderer in _renderers)
                    {
                        if (renderer == null || !renderer.enabled || !renderer.gameObject.activeInHierarchy ||
                            !(renderer is MeshRenderer || renderer is SkinnedMeshRenderer)) continue;
                        if (found) bounds.Encapsulate(renderer.bounds);
                        else { bounds = renderer.bounds; found = true; }
                    }
                    if (!found) { position = default; return false; }
                    position = bounds.center + Vector3.up * (bounds.extents.y + 0.2f);
                }
                return true;
            }
        }
    }
}
