using GR.AbTesting;
using UnityEngine;



public class MonetizationAbTest : AbTestBase
{
    public MonetizationAbTest(AbTestType type, string name) : base(type, name)
    {

    }

    public override void SetTestData(string testJson, bool isLocally)
    {
        try
        {
            test = Parse(testJson);
        }
        catch
        {
            test = Parse(AbTestManager.Instance.GetDefaultValueOfTest(AbTestType));
        }

        base.SetTestData(testJson,isLocally);
    }

    // FromJsonOverwrite keeps the field defaults for keys that are missing in the json.
    private static MonetizationAbTestJson Parse(string json)
    {
        var data = new MonetizationAbTestJson();
        JsonUtility.FromJsonOverwrite(json, data);
        return data;
    }

}

public class MonetizationAbTestJson : TestJsonBase
{
    public int adGap, adAtLevel;
    public bool isAutoInt;

    // Defaults apply when the key is missing from the fetched json.
    public bool isAppOpenEnabled = true, isBannerOn = true, isInterstitialOn = true, isMRecOn = true;
    public int firstSessionInterDelay = 50, userInactivityTimer = 20;
}


