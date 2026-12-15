********SetUP***********
> Ad ABTestingManager Prefab in the scene.
> assign basic data to the manger.
> Right now only 2 tests are applied.

*******Testing*****************
>Ad AbTestPanel in the scene from panel->prefab.
>Assign the AbTestManager Refference,
>if using Gr Dev then assign panel reference to it otherwise make a simple button and onButton Click call method:EnableHandlerPanel(true).

*****************Create Ab Test*******************
> Make a class then inherit it from AbTestBase.
> Override SetData method from parent.
> create Data class inherit it from AbtestJson which carry data fetched from firbase.
> write functionality of parsing string to class in SetData method.
> Assign default data and some data set in AbTestManager Prefab.
> Test is created it will fetch and save data Now How to Use that Data.
> In you class where you need to use that data fetched from the firebase you need to subscribe to method AbTestListener.OnAbTestFetched
> This method will provide you testType and testData you need to check the test type if type is same then you need to parse that data in to 
  data you created like this. example:

public void CheckingForAbTest(AbTestType testType, TestJsonBase abTest)
{
    if (testType != AbTestType.Monetization_Test)
    {
        return;
    }
    var test = (MonetizationAbTestJson)(abTest);
    Debug.Log("--------------Test Values Fetched------------------------------");
    Debug.Log("Ad Gap:" + test.adGap);
    Debug.Log("Ad timerInterstitial:" + test.isAutoInt);
    Debug.Log("Ad Level_NumberForAd:" + test.adAtLevel);
    adsSettings.interstitialGap = test.adGap;
    adsSettings.timerInterstitial = test.isAutoInt;
    Level_NumberForAd = test.adAtLevel;
}

