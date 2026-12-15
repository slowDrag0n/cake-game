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
                test = JsonUtility.FromJson<MonetizationAbTestJson>(testJson);
           
            
        }
        catch
        {
            test = JsonUtility.FromJson<MonetizationAbTestJson>(AbTestManager.Instance.GetDefaultValueOfTest(AbTestType));
        }

        base.SetTestData(testJson,isLocally);
    }

}

public class MonetizationAbTestJson : TestJsonBase
{
    public int adGap, adAtLevel;
    public bool isAutoInt;
}


