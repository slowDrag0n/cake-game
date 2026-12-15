using System;
using UnityEngine;

namespace GR.Monetization.AdsManagement
{
    public abstract class AdNetworkBase : MonoBehaviour
    {
        internal bool isInitialized;
        internal abstract void Initialize();
        public abstract bool HasInterstitial(bool doRequest);
        public abstract bool HasRewarded(bool doRequest);
    }

    [Serializable] public enum AdStatus
    {
        None,
        requested,
        showing,
        not_Found
    }

    [Serializable] public struct AdDetail
    {
        public AdStatus status;
        public bool isLoaded;
        public int RequestCounter;
    }
}