using System;
using System.Collections.Generic;
using GetOut.Interaction.Network;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GetOut.UI.Editor
{
    public static class LobbySceneValidator
    {
        private const string ScenePath = "Assets/Scenes/UI/Lobby.unity";

        public static void ValidateLobbyScene()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            LobbyUiController[] controllers = UnityEngine.Object.FindObjectsByType<LobbyUiController>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);

            if (controllers.Length != 1)
            {
                throw new InvalidOperationException(
                    $"Lobby 씬에는 LobbyUiController가 정확히 하나 있어야 합니다. 현재: {controllers.Length}");
            }

            LobbyUiIntegrationSlot[] integrationSlots = UnityEngine.Object.FindObjectsByType<LobbyUiIntegrationSlot>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);
            if (integrationSlots.Length != 1 || integrationSlots[0].Controller != controllers[0])
            {
                throw new InvalidOperationException(
                    "Lobby 씬의 Network 바인딩 슬롯 또는 Controller 참조가 올바르지 않습니다.");
            }

            LobbyNetworkBinder[] binders = UnityEngine.Object.FindObjectsByType<LobbyNetworkBinder>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);
            if (binders.Length != 1 || binders[0].gameObject != integrationSlots[0].gameObject)
            {
                throw new InvalidOperationException(
                    "LobbyNetworkBinder가 Integration Slot과 같은 오브젝트에 정확히 하나 있어야 합니다.");
            }

            List<string> forbiddenComponents = new List<string>();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Component component in root.GetComponentsInChildren<Component>(true))
                {
                    if (component == null)
                    {
                        continue;
                    }

                    Type type = component.GetType();
                    string typeName = type.FullName ?? type.Name;
                    if (typeName.Contains("NetworkRunner", StringComparison.Ordinal) ||
                        typeName.Contains("NetworkServices", StringComparison.Ordinal))
                    {
                        // 러너와 서비스는 Bootstrap 이 소유하는 단일 개체다. 로비에 또 있으면
                        // 그것이 이 가드가 원래 잡으려던 사고다 — 예외 없이 막는다.
                        forbiddenComponents.Add($"{component.gameObject.name}: {typeName}");
                        continue;
                    }

                    if (!typeName.Contains("NetworkObject", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    // <b>연습장 노드만 예외다.</b> 4516386b0「대기방을 연습장으로」가 로비에서
                    // 무한탄창 사격을 붙이면서 복제 개체(NetworkObject)를 로비 씬에 들였다.
                    // 그때 이 가드를 같이 고치지 않아 ValidateEntryScene 을 타는 하네스 36개와
                    // 배치 빌드가 전부 멈춰 있었다(2026-09-18 ~ 2026-09-21).
                    //
                    // <b>이름이 아니라 타입으로 가른다.</b> "LobbyInteractionSystems" 같은 문자열은
                    // 오브젝트 이름을 바꾸는 순간 조용히 통과하거나 조용히 막힌다. 연습장을 연습장이게
                    // 하는 것은 LobbyPracticeIssuer 이므로 그것을 단 노드만 복제 개체를 가질 수 있다.
                    if (component.GetComponent<LobbyPracticeIssuer>() == null)
                    {
                        forbiddenComponents.Add($"{component.gameObject.name}: {typeName}");
                    }
                }
            }

            if (forbiddenComponents.Count > 0)
            {
                throw new InvalidOperationException(
                    "Lobby 씬에 UI 소유권 밖의 네트워크 컴포넌트가 있습니다:\n" +
                    string.Join("\n", forbiddenComponents));
            }

            Debug.Log(
                "[GetOut.UI] Lobby scene validation passed: " +
                "controller=1, integration slot=1, network binder=1, " +
                "network components=0 (연습장 노드의 NetworkObject 는 허용)");
        }
    }
}
