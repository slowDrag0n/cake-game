
using UnityEngine;
using UnityEngine.Events;

namespace GR.Monetization.AdsManagement
{
    public class MrecLoadingScreen : MonoBehaviour
    {
        [SerializeField] private RectTransform loadingFillRT;
        [SerializeField] private float splashTime = 7f, editorSplashTime = 1.5f, slowDownAtFill = 0.7f;
        [SerializeField] private bool showMrec, invokeScreenEndFirstTime;
        private float _startingFillXPos, _lastFill;
        private bool _fillImmediately, _firstTimeLoad, _mrecShown;
        private static MrecLoadingScreen _instance;
        internal static bool isLoading;
        [SerializeField] public UnityEvent onLoadingScreenEnded;
        
        private void Awake()
        {
#if UNITY_EDITOR
            splashTime = editorSplashTime;
#endif
            _startingFillXPos = loadingFillRT.anchoredPosition.x;
            _fillImmediately = false;
            _instance = this;
            isLoading = true;
            _firstTimeLoad = Time.time < 3;
        }

        private void Start()
        {
            _mrecShown = false;
            
            if (_firstTimeLoad)
            {
                EndTheScreen();
            }
            else
            {
                transform.SetAsLastSibling();

                if(showMrec)
                {
                    _mrecShown = true;
                    //AdsManager.Instance.ShowMrec();
                }
            }
        }

        private float FillAmountAddition
        {
            set
            {
                _lastFill += value;
                loadingFillRT.anchoredPosition = new Vector2(Mathf.Lerp(_startingFillXPos, 0, _lastFill), 0);
            }
        }

        private void Update()
        {
            if(!isLoading)
                return;
        
            var progressionAddition = Time.deltaTime / splashTime;

            progressionAddition *= _lastFill > slowDownAtFill ? 0.5f : 2f;

            if (_fillImmediately && _lastFill < 0.925)
                progressionAddition *= 15f;

            FillAmountAddition = progressionAddition;

            if (_lastFill >= 1)
            {
                EndTheScreen();
            }
        }

        private void EndTheScreen()
        {
            isLoading = false;
            _instance = null;
        
            if((_firstTimeLoad && invokeScreenEndFirstTime) || (!_firstTimeLoad))
                onLoadingScreenEnded?.Invoke();

            if (_mrecShown)
            {
                //AdsManager.Instance.HideMrec();
            }
            
            Destroy(gameObject);
        }
    }
}