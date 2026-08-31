using UnityEngine;

namespace GetOut.Player
{
    // 씬에 배치된 스폰 지점을 보관한다.
    // MonoBehaviour 그대로 — 네트워크 상태가 없고 씬 데이터만 들고 있다.
    public class PlayerSpawnPoints : MonoBehaviour
    {
        // TODO 1: 집주인 스폰 지점 (1개)
        //         [SerializeField] private Transform ...
        [SerializeField] private Transform homeownerSpawn;
        // TODO 2: 도둑 스폰 지점 (여러 개)
        //         Transform[] 배열로 선언한다
        [SerializeField] private Transform[] thiefSpawns;
        // TODO 3: 집주인 지점을 꺼내는 메서드
        //         public Transform GetHomeownerSpawn()
        public Transform GetHomeownerSpawn()
        {
            return homeownerSpawn;
        }
        // TODO 4: 도둑 지점을 순서대로 꺼내는 메서드
        //         public Transform GetThiefSpawn(int index)
        //
        //         함정 — index 가 배열 길이를 넘으면 어떻게 될까?
        //         6번째 도둑이 들어오면 IndexOutOfRangeException 이 난다.
        //         어떻게 처리할지 생각해볼 것.
        public Transform GetThiefSpawn(int idx)
        {
            if (idx < 0 || idx >= thiefSpawns.Length) {
                Debug.LogError($"도둑 스폰 지점 인덱스 범위 초과: {idx} (총 {thiefSpawns.Length}개)");
                return null; }
            return thiefSpawns[idx];
        }
        private void OnDrawGizmos()
        {
            //집주인 - 파란색
            if(homeownerSpawn != null)
            {
                Gizmos.color = Color.blue;
                Gizmos.DrawWireSphere(homeownerSpawn.position, 0.5f);
                Gizmos.DrawRay(homeownerSpawn.position, homeownerSpawn.forward * 2f);
            }
            // 도둑 — 빨간색
            Gizmos.color = Color.red;
            foreach (var point in thiefSpawns)
            {
                if (point == null) continue;
                Gizmos.DrawWireSphere(point.position, 0.5f);
                Gizmos.DrawRay(point.position, point.forward * 2f);
            }
        }
    }
}