using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class SettingScreen : UiPanel
{
    public Button CloseBtn;

    private void OnEnable()
    {
        GameAds.ShowMrec(AdLocation.SettingPanel);

        CloseBtn.onClick.AddListener(delegate
        {
            EventManager.DoFireHideUiEvent(UiType.Setting);
            SoundController.Instance.PlaySound(SoundType.Click);
        });
    }

    private void OnDisable()
    {
        GameAds.HideMrec();

        CloseBtn.onClick.RemoveAllListeners();
    }
}
