using UnityEngine;

namespace GR.AbTesting
{
    public class AbTestBase 
    {
        public AbTestType AbTestType;
        public string testName;
        public TestJsonBase test;
        bool testAppliedLocally;
        internal string remarks;
        
        
        public bool isTestAppliedLocally => testAppliedLocally;

        public AbTestBase(AbTestType type, string name)
        {
            AbTestType = type;
            testName = name;
            testAppliedLocally = false;
        }

        public virtual void SetTestData(string test,bool isLocally)
        {
            testAppliedLocally = isLocally;
            if (isLocally)
            {
                remarks = "Test Applied Locally";
            }
            else
            {
                remarks = "Test Fetched From FireBase";
            }
        }

        public void ApplyLastFetchedTest()
        {
            AbTestListener.InvokeForType(AbTestType, test);
        }


       
    }

    public class TestJsonBase
    {
        public string testVariant;
    }
}
