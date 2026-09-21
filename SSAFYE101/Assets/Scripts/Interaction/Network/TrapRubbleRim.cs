using UnityEngine;

namespace GetOut.Interaction.Network
{
    // <b>구멍 테두리에 널빤지를 두르는 공용 수법</b> — 바닥 붕괴(FloorCollapseView)와 바운스 천장 구멍
    // (BounceCeilingView)이 같은 잔해 아트를 같은 방법으로 두른다.
    //
    // <b>아트가 네 변을 못 두른다.</b> 실측(PlacedTrap_Collapse/Debris): 경첩이 앞뒤 두 변
    // (z = ±0.98)에만 있고, 그 변에서도 x = ±0.4·±0.8 네 자리뿐이라 <b>한가운데(x = 0)가 비어 있다.</b>
    // 한 장만 깔면 좌우 두 변에는 널빤지가 아예 없고, 앞뒤 변은 가운데가 뚫린다.
    //
    // 그래서 두 가지를 한다 — <b>90°씩 돌려 네 장을 겹치고</b>(네 변), <b>안쪽 경첩을 x = 0 으로
    // 복제한다</b>(각 변의 한가운데). 새 아트를 만들지 않고 있는 모델을 쓰므로 재질도 크기도 따로
    // 놀지 않는다.
    public static class TrapRubbleRim
    {
        // 잔해 아트의 경첩 줄이 서 있는 x 자리는 ±0.4·±0.8 넷뿐이다 — 안쪽 줄을 복제해 한가운데를 메운다.
        private const float MidHingeX = 0.4f;
        private const float HingeMatchEpsilon = 0.05f;

        // 이보다 아래에 있는 자식은 <b>떨어진 조각</b>(FallenBoard·Litter)이다 — 테두리가 아니라
        // 아래층에 쌓이는 것이라 두 뷰 모두 쓰지 않는다.
        public const float FallenPieceLocalY = -1f;

        /// <summary>
        /// 변 한가운데를 메운다. 앞뒤(z = ±0.98) 한 장씩만 뜬다 — 넷을 다 복제하면 같은 자리에 두 장이 겹친다.
        /// </summary>
        public static void FillEdgeMidpoints(Transform art)
        {
            if (art == null)
            {
                return;
            }
            Transform front = null;
            Transform back = null;
            // 먼저 고르고 나중에 복제한다 — 도는 중에 자식을 늘리면 열거가 깨진다.
            foreach (Transform piece in art)
            {
                if (!piece.gameObject.activeSelf)
                {
                    continue;
                }
                Vector3 local = piece.localPosition;
                if (Mathf.Abs(Mathf.Abs(local.x) - MidHingeX) > HingeMatchEpsilon)
                {
                    continue;
                }
                if (local.z > 0f)
                {
                    front = front ?? piece;
                }
                else
                {
                    back = back ?? piece;
                }
            }
            CloneToMidpoint(front, art);
            CloneToMidpoint(back, art);
        }

        private static void CloneToMidpoint(Transform source, Transform art)
        {
            if (source == null)
            {
                return;
            }
            Transform clone = Object.Instantiate(source.gameObject, art).transform;
            clone.name = source.name + "_Mid";
            clone.localPosition = new Vector3(0f, source.localPosition.y, source.localPosition.z);
            clone.localRotation = source.localRotation;
            clone.localScale = source.localScale;
        }

        /// <summary>
        /// 떨어진 조각(아래층에 쌓이는 판자·부스러기)을 내린다. 팀 결정 2026-09-13 — 층고가 자리마다
        /// 달라(실측 0.1~4.6m) 아트가 가정한 낙차 3m 가 맞는 자리가 거의 없고, 아래층에 물건이 생기는
        /// 것 자체를 원하지 않는다.
        /// </summary>
        public static void HideFallenPieces(Transform art)
        {
            if (art == null)
            {
                return;
            }
            foreach (Transform piece in art)
            {
                if (piece.localPosition.y < FallenPieceLocalY)
                {
                    piece.gameObject.SetActive(false);
                }
            }
        }
    }
}
