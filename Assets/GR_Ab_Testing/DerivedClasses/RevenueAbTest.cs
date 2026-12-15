using GR.AbTesting;
using UnityEngine;

public class RevenueAbTest : AbTestBase
{
    public RevenueAbTest(AbTestType type, string name) : base(type, name)
    {
    }

    public override void SetTestData(string testString,bool isLocally)
    {
        try
        {
                test = JsonUtility.FromJson<RevenueAbTestJson>(testString);
           

        }
        catch
        {
            test = JsonUtility.FromJson<RevenueAbTestJson>(AbTestManager.Instance.GetDefaultValueOfTest(AbTestType));
           
        }
        base.SetTestData(testString,isLocally);
    }
}
public class RevenueAbTestJson :TestJsonBase
{
    public float adRevThreshold, minRevThreshold;
    public int impThreshold;
}

