using GR.Essectials;
using UnityEngine;
using UnityEngine.UI;
using Color = UnityEngine.Color;

namespace GR.Monetization.AdsManagement
{
    [RequireComponent(typeof(Button))]

    public class RewardedAdButton : MonoBehaviour
    {
        [SerializeField] private Image adIconImage;
        [SerializeField] private bool useSameColor;
        [SerializeField] private Color loadingIconColor;
        [Space(10)]
        [SerializeField] private bool clockWiseLoadingIconRotation;
        [SerializeField] private float recheckingTime, loadingAdRotationAngle = 10;
        
        //-private fields
        private Button _myButton;
        private Sprite _myDefaultAdIconSprite, _loadingAdIconSprite;
        private Color _myDefaultAdIconColor;
        private float _recheckingTimer = 3;
        private Quaternion _adIconDefaultRotation;
        private RectTransform _adIconRT;
        private bool _adAvailable, _canShowLoadingIcon;

        private void Start()
        {
            _myButton = GetComponent<Button>();
            
            _myButton.onClick.AddListener(EnableAdLoadingIcon);
            _myDefaultAdIconColor = adIconImage.color;
            _myDefaultAdIconSprite = adIconImage.sprite;
            _recheckingTimer = recheckingTime;
            _loadingAdIconSprite = AdsManager.Instance.adsSettings.adLoadingIcon;
            _adIconRT = adIconImage.GetComponent<RectTransform>();
            adIconImage.preserveAspect = true;
            CheckAdAvailability();

            if (useSameColor)
            {
                loadingIconColor = _myDefaultAdIconColor;
            }

            if (clockWiseLoadingIconRotation)
            {
                loadingAdRotationAngle *= -1;
            }
        
            _myButton.colors = new ColorBlock
            {
                disabledColor = _myButton.colors.normalColor,
                normalColor = _myButton.colors.normalColor,
                highlightedColor = _myButton.colors.normalColor,
                selectedColor = _myButton.colors.normalColor,
                colorMultiplier = 1,
                fadeDuration = 0.1f,
                pressedColor = new Color(_myButton.colors.normalColor.r, _myButton.colors.normalColor.g,
                    _myButton.colors.normalColor.b,_myButton.colors.normalColor.a*0.8f)
            };
        }

        private void Update()
        {
            if(!_canShowLoadingIcon)
                return;
            
            
            _recheckingTimer -= Time.deltaTime;

            if (_recheckingTimer <= 0)
            {
                _recheckingTimer = recheckingTime;
                CheckAdAvailability();
            }

            if (!_adAvailable)
            {
                adIconImage.sprite = _loadingAdIconSprite;
                adIconImage.color = loadingIconColor;
                _adIconRT.Rotate(new Vector3(0,0,loadingAdRotationAngle));
            }
        }

        private void CheckAdAvailability()
        {
            if (!AdsManager.CanCheckAdButtonAdAvailability || !_canShowLoadingIcon)
                return;
        
            _adAvailable = GR_Extensions.InternetAvailable && AdsManager.Instance.RewardedAdAvailable;
            if (_adAvailable)
            {
                adIconImage.sprite = _myDefaultAdIconSprite;
                adIconImage.color = _myDefaultAdIconColor;
                _adIconRT.rotation = _adIconDefaultRotation;
            }
            else
            {
                adIconImage.sprite = _loadingAdIconSprite;
                adIconImage.color = loadingIconColor;
            }
        }
        
        public void EnableAdLoadingIcon()
        {
            _canShowLoadingIcon = true;
            CheckAdAvailability();
        }
    }
}