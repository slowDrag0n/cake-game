using GR.Monetization.AdsManagement;
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace GR.Monetization
{
    public class SplashScreenManager : MonoBehaviour
    {
        [SerializeField] private RectTransform loadingFillRT;
        [SerializeField] private float splashTime = 7f, editorSplashTime = 1.5f, slowDownAtFill = 0.7f;
        [SerializeField] private bool invokeSplashScreenEndedOnSceneLoad;
        private float _startingFillXPos, _lastFill;
        private bool _fillImmediately;
        private static SplashScreenManager _instance;
        internal static bool isLoading;
        [SerializeField] public UnityEvent onSplashScreenEnded;
        private AsyncOperation _asyncScene;


        [SerializeField]

        bool IsFirstLaunch
        {
            get => PlayerPrefs.GetInt("Lunch", 0) == 0;
            set => PlayerPrefs.SetInt("Lunch", 5);
        }
        private void Awake()
        {
#if UNITY_EDITOR
            splashTime = editorSplashTime;
#endif
            _startingFillXPos = loadingFillRT.anchoredPosition.x;
            _fillImmediately = false;
            _instance = this;
            isLoading = true;
        }

        private void Start()
        {
            //if (!_firstTimeLoad)
            //{
            //    EndTheSplash();
            //}
            //else
            
            {
                transform.SetAsLastSibling();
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

        private IEnumerator LoadSceneAsync(int sceneBuildIndex)
        {
            _asyncScene = SceneManager.LoadSceneAsync(sceneBuildIndex);
            _asyncScene.allowSceneActivation = false;
            while (!_asyncScene.isDone&& isLoading)
            {
                    if (_asyncScene.progress >= 0.9f && progressionAddition >= 0.95f || AdsManager.isAppOpenReady)
                    {
                        {
                        EndTheSplash();
                        }
                        _asyncScene.allowSceneActivation = true;
                        yield return null;

                    }
                yield return null;
            }

        }
        float progressionAddition;
        private void Update()
        {
            if (!isLoading)
                return;

            progressionAddition = Time.deltaTime / splashTime;

            progressionAddition *= _lastFill > slowDownAtFill ? 0.5f : 2f;

            if (_fillImmediately && _lastFill < 0.925)
                progressionAddition *= 15f;

            FillAmountAddition = progressionAddition;

            if (_lastFill >= 1)
            {
                EndTheSplash();
            }
        }

        private void EndTheSplash()
        {
            isLoading = false;
            _instance = null;

            Debug.Log("end Splash");
            if (IsFirstLaunch)
            {
                IsFirstLaunch = false;
            }
            if (invokeSplashScreenEndedOnSceneLoad)
                onSplashScreenEnded?.Invoke();

            Destroy(gameObject);
        }

        internal static void FillImmediately()
        {
            if (!_instance)
            {
                Debug.LogError("Splash Screen Instance was not found");
                return;
            }

            _instance._fillImmediately = true;
        }

        public void SplashScreenEndedExample()
        {
            Debug.Log("Splash Screen Ended");
        }



    }
}