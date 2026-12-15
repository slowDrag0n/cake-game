using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class InGameLoadingSequence : LevelSequence
{
    protected override void Start()
    {
        var canvas = GetComponentInChildren<Canvas>(true);
        canvas.worldCamera = Camera.main;
    }

    private void OnEnable()
    {
        GameAds.ShowMrec(AdLocation.InGameLoading);
    }

    private void OnDisable()
    {
        GameAds.HideMrec();
    }
}
