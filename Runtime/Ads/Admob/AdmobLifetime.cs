#if BICUTIL_ADMOB
using System;
using System.Collections;
using UnityEngine;

namespace BicUtil.Ads
{
    // Native-ad work belongs to the application, not to a scene's Tween pool.
    // Real-time waits also keep the original backoff while gameplay is paused.
    internal sealed class AdmobLifetime : MonoBehaviour
    {
        private static AdmobLifetime instance;
        private static bool quitting;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() { instance = null; quitting = false; }

        internal static void Schedule(float seconds, Action action)
        {
            if (quitting) return;
            if (instance == null)
            {
                var owner = new GameObject("BicLib AdMob Lifetime");
                DontDestroyOnLoad(owner);
                instance = owner.AddComponent<AdmobLifetime>();
            }
            instance.StartCoroutine(instance.Delayed(Mathf.Max(0f, seconds), action));
        }

        private IEnumerator Delayed(float seconds, Action action)
        {
            yield return new WaitForSecondsRealtime(seconds);
            if (quitting) yield break;
            try { action?.Invoke(); }
            catch (Exception error) { Debug.LogException(error); }
        }

        private void OnApplicationQuit() { quitting = true; }
    }
}
#endif
