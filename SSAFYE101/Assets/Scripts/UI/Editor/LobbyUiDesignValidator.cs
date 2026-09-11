using System;
using System.Linq;
using System.Reflection;
using GetOut.Network;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace GetOut.UI.Editor
{
    /// <summary>S297 로비 디자인의 런타임 생성 계층과 데이터 바인딩을 빠르게 검증한다.</summary>
    public static class LobbyUiDesignValidator
    {
        public static void RunBatch()
        {
            GameObject owner = new GameObject("S297_LobbyUiDesignValidator");
            try
            {
                LobbyUiController controller = owner.AddComponent<LobbyUiController>();
                typeof(LobbyUiController).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                    ?.Invoke(controller, null);

                CanvasScaler scaler = owner.GetComponentInChildren<CanvasScaler>(true);
                Require(scaler != null && Mathf.Approximately(scaler.matchWidthOrHeight, 1f),
                    "CanvasScaler가 세로 안전 영역 기준이 아닙니다.");

                controller.SetLocalPreviewEnabled(false);
                controller.PresentLoadout(
                    new[] { new WeaponSlotState(0, "TranquilizerGun", 125, 1000, false) },
                    new[]
                    {
                        new TrapSlotState(0, "Lego", 4, 4, false),
                        new TrapSlotState(1, "Banana", 0, 0, false),
                        new TrapSlotState(2, "Slime", int.MaxValue, int.MaxValue, true)
                    });

                TMP_Text[] texts = owner.GetComponentsInChildren<TMP_Text>(true);
                Require(texts.Any(text => text.name == "Count" && text.text == "125 / 1000"),
                    "무기 수량 전체 문자열이 HUD에 반영되지 않았습니다.");
                Require(texts.Any(text => text.name == "Count" && text.text == "2147483647 / 2147483647"),
                    "긴 함정 수량 전체 문자열이 휠에 반영되지 않았습니다.");
                Require(owner.GetComponentsInChildren<RawImage>(true).Count(image => image.texture != null) >= 5,
                    "승인된 무기·함정 이미지가 HUD와 휠에 연결되지 않았습니다.");

                Transform wheel = owner.transform.Find(
                    "Canvas_Lobby/Screen_PartyLobby/Layer_InteractiveHud/Overlay_TrapRadialWheel/Wheel");
                Require(wheel != null && Enumerable.Range(1, 3).All(index =>
                    wheel.Find($"Slot_{index}")?.gameObject.activeSelf == true),
                    "3종 원형 휠 슬롯이 생성되지 않았습니다.");

                controller.PresentCountdownTick(5);
                Transform interactive = owner.transform.Find(
                    "Canvas_Lobby/Screen_PartyLobby/Layer_InteractiveHud");
                Transform countdown = owner.transform.Find("Canvas_Lobby/Overlay_Countdown");
                Require(interactive != null && !interactive.gameObject.activeSelf,
                    "Countdown에서 Interactive HUD가 숨겨지지 않았습니다.");
                Require(countdown != null && countdown.gameObject.activeSelf,
                    "Countdown 역할 카드가 표시되지 않았습니다.");

                Debug.Log("[UI-297] PASS: 반응형 가장자리 HUD, 승인 아이콘, 실제 수량, 3종 휠, Countdown HUD 숨김");
                if (Application.isBatchMode) EditorApplication.Exit(0);
            }
            catch (Exception exception)
            {
                Debug.LogError("[UI-297] FAIL: " + exception);
                if (Application.isBatchMode) EditorApplication.Exit(1);
                else throw;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(owner);
            }
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
