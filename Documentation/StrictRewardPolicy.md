# Strict rewarded provider policy

`AdsManager.StrictRewardBased = true` opts a caller into a single explicit
`RewardOnlyPlatform`. Readiness and playback bypass fallback/default/last
platforms. A missing or unready provider fails immediately. Only its `Finished`
callback advances success cooldown; skipped/failed callbacks cannot become
success due to elapsed time. Duplicate callbacks are ignored. The default is
false, preserving existing callers and interstitial/banner behavior.

The application must assign an earned-reward SDK provider and initialize its
SDK asynchronously, then load rewarded inventory as usual. This API does not
initialize the provider and does not infer a reward from closing an ad.

Validated in azquiz Meeting10Validation (Unity6000.0.80f1): unready native with
ready local fallback, immediate failure without invoking local, skipped result
with admitRewardTime=-1, and duplicate earned callbacks. Parent logs:
/Users/LitQoo/build/azquiz/meeting10-88/logs/compile3.log (71 total model checks).
Actual SDK playback is an application integration check, separate from this
policy validation.
