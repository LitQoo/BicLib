using UnityEngine;
#if BICUTIL_ADMOB
using System;
using System.Collections;
using System.Collections.Generic;
using BicUtil.Tween;
using GoogleMobileAds.Api;

namespace BicUtil.Ads
{
    public class AdmobBannerController : MonoBehaviour, IAdsBanner
    {   
        private static float reloadTime = 30f; 
        #region InstantData
        private BannerView bannerView;
        private bool reloadPending;
        private string unitId, requestId;
        private System.Threading.SynchronizationContext context;
        private Action<AdmobRevenue> paid;
        private Func<Dictionary<string,object>> captureContext;
        private Action<AdmobAdDiagnostic> lifecycle;
        private readonly Dictionary<string,AdmobImpression> impressions = new Dictionary<string,AdmobImpression>();
        private readonly object impressionGate = new object();
        private ResponseInfo lastResponse;
        private AdmobImpression lastImpression;
        internal void ConfigureTelemetry(Action<AdmobRevenue> paid,Func<Dictionary<string,object>> capture,Action<AdmobAdDiagnostic> lifecycle)
        {this.paid=paid;captureContext=capture;this.lifecycle=lifecycle;}
        private void Dispatch(Action action)
        {if(context!=null)context.Post(_=>action(),null);else BicTween.RunOnMainThread(action);}
        private AdmobImpression CurrentImpression(ResponseInfo info)
        {
            lock(impressionGate)
            {
                string key=info?.GetResponseId();if(string.IsNullOrEmpty(key))key=requestId;
                if(!impressions.TryGetValue(key,out var value))
                {value=new AdmobImpression(unitId,"banner",requestId,captureContext);impressions.Add(key,value);}
                lastResponse=info;lastImpression=value;return value;
            }
        }
        private AdmobImpression SafeImpression(BannerView view,out ResponseInfo response)
        {
            try{response=view.GetResponseInfo();if(response!=null)return CurrentImpression(response);}
            catch(Exception){/* A late callback can outlive the native view. Use the last actual loaded creative. */}
            lock(impressionGate){response=lastResponse;return lastImpression;}
        }
        private void Trace(string stage,int error=-1)
        {lifecycle?.Invoke(new AdmobAdDiagnostic{Format="banner",Stage=stage,AdUnitId=unitId,LoadRequestId=requestId,ErrorCode=error});}
        #endregion

        #region LifeCycle
        private void OnDestroy() {
            BicTween.Cancel(this.gameObject);
            AdsManager.Instance.RemoveBanner(this);
            if(bannerView != null){
                bannerView.Destroy();
                bannerView = null;
            }
        }
        #endregion

        #region Logic
        private object adsPlacement;
        private Action<IAdsBanner> onLoadBannerAction;
        public void Load(string _unitId, object _adsPlacement, Action<IAdsBanner> _onLoadBannerAction, AdRequest _request){
            unitId=_unitId;requestId=Guid.NewGuid().ToString("N");context=System.Threading.SynchronizationContext.Current;
            adsPlacement = _adsPlacement;
            onLoadBannerAction = _onLoadBannerAction;
            bannerView = new BannerView(_unitId, AdSize.Banner, AdPosition.Top);
            var view=bannerView; // Retained by native callbacks even after this component is destroyed.
            bannerView.OnBannerAdLoadFailed += _error=>Dispatch(() => {
                if(this != null) {Trace("load_failed",_error.GetCode());reloadBanner();}
            });
            bannerView.OnBannerAdLoaded += ()=>onLoaded(view);
            bannerView.OnAdImpressionRecorded += () => {
                var captured=SafeImpression(view,out _);captured?.BindShowContext();
                Dispatch(()=>{if(this!=null)Trace("impression");});
            };
            bannerView.OnAdPaid += value => {
                var captured=SafeImpression(view,out var response);
                captured?.Paid(value,response?.GetResponseId(),response?.GetLoadedAdapterResponseInfo()?.AdSourceName,paid);
            };
            StartCoroutine(LoadAfterDelay(_request));
        }

        private IEnumerator LoadAfterDelay(AdRequest request)
        {yield return new WaitForSecondsRealtime(.1f);Trace("load_started");bannerView?.LoadAd(request);}

        private void onLoaded(BannerView view)
        {
            requestId=Guid.NewGuid().ToString("N"); // Native banner refresh = a new loaded creative.
            CurrentImpression(view.GetResponseInfo());
            Dispatch(()=>{if(this==null)return;reloadTime=30f;Trace("loaded");onLoadBannerAction?.Invoke(this);});
        }

        // private void reloadBanner(object sender, AdFailedToLoadEventArgs e)
        // {
        //     BicTween.RunOnMainThread(reloadBanner);
        // }


        private void reloadBanner(){
            if(reloadPending) return;
            reloadPending = true;
            reloadTime = Mathf.Min(reloadTime * 2f, 600f);
            StartCoroutine(ReloadAfterDelay(reloadTime));
        }
        private IEnumerator ReloadAfterDelay(float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
                var _log = "reload time is " + reloadTime.ToString();
                try{
                    if(adsPlacement == null){
                        _log += "/adsPlacement is null";
                    }

                    if(AdsManager.Instance == null){
                        _log += "/AdsManager.Instance is null";
                    }

                    if(this.gameObject == null){
                        _log += "/this.gameobejct is null";
                    }

                    AdsManager.Instance.CreateBanner(adsPlacement, Color.black, onLoadBannerAction);
                    _log += "/2";
                    Destroy(this.gameObject);
                    _log += "/3";
                }catch(System.Exception _e){
                    Debug.LogError("reload banner error " + _log);
                    BicUtil.Analytics.Analytics.LogException(_e);
                }
        }
        #endregion

        #region IAdsBanner
        public void Destroy()
        {
            BicTween.Cancel(this.gameObject);
            Destroy(this.gameObject);
            if(bannerView != null){
                bannerView.Destroy();
                bannerView = null;
            }
        }

        public void Hide()
        {
            bannerView?.Hide();
        }

        public bool IsReady()
        {
            return true;
        }

        public void SetPosition(Transform _parent, Vector2 _position)
        {
            this.transform.SetParent(_parent);
            this.transform.localPosition = _position;

            if(_parent.localPosition.y > 0){
                bannerView.SetPosition(AdPosition.Top);
            }else{
                bannerView.SetPosition(AdPosition.Bottom);
            }
        }

        public void Show()
        {
            if(bannerView==null)return;
            CurrentImpression(bannerView.GetResponseInfo()).BindShowContext();
            bannerView.Show();
        }
        #endregion
    }
}
#else
namespace BicUtil.Ads
{
    public class AdmobBannerController : MonoBehaviour{

    }
}
#endif
