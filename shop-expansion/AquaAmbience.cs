using UnityEngine;

namespace ShopExpansion
{
    // 0.11.25: 양식장 방에 있는 동안 물속 배경음(Sounds/underwater-ambience.mp3)을 반복 재생한다.
    //  - 들어오면 천천히 커지고, 나가면 천천히 작아져 멈춘다.
    //  - 크기는 게임 환경음(AudioSourceAmbient) 볼륨을 따른다 (설정에서 환경음을 줄이면 같이 줄어든다).
    internal class AquaAmbience : MonoBehaviour
    {
        private const string Key = "underwater-ambience";
        private const float Gain = 0.8f;      // 환경음 볼륨 대비
        private const float FadeSeconds = 1.2f;

        private AudioSource src;
        private float level; // 0..1 페이드

        private void Awake()
        {
            src = gameObject.AddComponent<AudioSource>();
            src.loop = true;
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.volume = 0f;
        }

        private static bool InAquarium()
        {
            int room = Rooms.Current;
            return room > 0 && Rooms.Purpose(room)?.Key == "aquaculture";
        }

        private static float BaseVolume()
        {
            try
            {
                AudioSource amb = AudioManager.Exists ? AudioManager.Instance.audioSourceAmbient : null;
                return amb != null ? amb.volume : 0.5f;
            }
            catch { return 0.5f; }
        }

        private void Update()
        {
            bool want = InAquarium();
            if (want && src.clip == null)
            {
                try
                {
                    src.clip = AudioManager.Instance.audioDirectory.GetAudioClip(ModHelper.GetSoundIdentifier(ShopExpansionMod.ModId, Key));
                    if (src.clip == null) Debug.LogWarning("[ShopExpansion] ambience clip not found");
                }
                catch (System.Exception ex) { Debug.LogWarning("[ShopExpansion] ambience: " + ex.Message); }
            }
            if (src.clip == null) return;

            level = Mathf.MoveTowards(level, want ? 1f : 0f, Time.unscaledDeltaTime / FadeSeconds);
            src.volume = level * Gain * BaseVolume();
            if (level > 0f && !src.isPlaying) src.Play();
            else if (level <= 0f && src.isPlaying) src.Stop();
        }
    }
}
