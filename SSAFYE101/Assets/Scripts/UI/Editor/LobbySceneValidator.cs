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

                    if (IsForbiddenNetworkComponent(component))
                    {
                        forbiddenComponents.Add($"{component.gameObject.name}: {component.GetType().FullName}");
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
                "forbidden network components=0 (연습장·로비 공의 NetworkObject 허용)");
        }

        // Bootstrap 소유 러너/서비스는 예외 없이 금지한다. 승인된 씬 복제 개체만 타입으로 허용한다.
        internal static bool IsForbiddenNetworkComponent(Component component)
        {
            if (component == null) return false;
            Type type = component.GetType();
            string typeName = type.FullName ?? type.Name;
            if (typeName.Contains("NetworkRunner", StringComparison.Ordinal) ||
                typeName.Contains("NetworkServices", StringComparison.Ordinal)) return true;
            if (!typeName.Contains("NetworkObject", StringComparison.Ordinal)) return false;
            // 부모나 이름으로 허용하면 무관한 자식 NetworkObject까지 통과하므로 같은 노드만 본다.
            return component.GetComponent<LobbyPracticeIssuer>() == null &&
                   component.GetComponent<LobbyBall>() == null;
        }
    }
}
