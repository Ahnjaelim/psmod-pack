using System.Collections;
using UnityEngine;

namespace MapExtension
{
    // 게임 1.0.1.5 스캐너 5: 다른 오브젝트(CustomUIManager 등)의 StartCoroutine 호출은 거부됨.
    // 모드 전용 오브젝트 하나를 두고, 그 오브젝트가 자기 자신에서 코루틴을 돌린다. (0.43.5)
    internal class CoroutineHost : MonoBehaviour
    {
        private static CoroutineHost instance;

        internal static CoroutineHost Get()
        {
            if (instance == null)
            {
                var go = new GameObject("MapExtension.CoroutineHost");
                Object.DontDestroyOnLoad(go);
                instance = go.AddComponent<CoroutineHost>();
            }
            return instance;
        }

        internal static Coroutine Run(IEnumerator routine) => Get().Begin(routine);

        internal static void Stop(Coroutine c)
        {
            if (c != null && instance != null) instance.End(c);
        }

        private Coroutine Begin(IEnumerator routine) => StartCoroutine(routine);

        private void End(Coroutine c) => StopCoroutine(c);
    }
}
