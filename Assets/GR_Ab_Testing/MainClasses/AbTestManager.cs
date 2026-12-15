using GR.Monetization.AdsManagement;
using System;
using System.Collections.Generic;
using UnityEngine;
namespace GR.AbTesting
{
    public class AbTestManager : MonoBehaviour
    {
        public static AbTestManager Instance;
        public AbTestData testData;
        internal bool isLocally;
        internal List<AbTestBase> testJsonBases= new List<AbTestBase>();

        public void ONStart()
        {
            Instance = this;
            for(int i=0; i < testData.records.Length; i++)
            {
               AbTestBase tempTest = null;
                switch (testData.records[i].AbTestType)
                {
                    case AbTestType.None:
                        tempTest = null;
                        break;
                    case AbTestType.Monetization_Test:
                        tempTest = new MonetizationAbTest(testData.records[i].AbTestType, testData.records[i].testName);
                        break;
                    case AbTestType.Revenue_Test:
                        tempTest = new RevenueAbTest(testData.records[i].AbTestType, testData.records[i].testName);
                        break;
                   
                }
                if (tempTest!=null)
                {
                    testJsonBases.Add(tempTest);
                }
            }
            SetLastFetchedValues();
            isLocally = SetTestLocally;
            if (!isLocally)
            {
                FirebaseManager.OnRemoteConfigDataLoad += OnFetchRemoteConfigSuccess;
                FirebaseManager.OnRemoteConfigDataFailed += OnFetchRemoteConfigFailed;
            }
            else
            {
                SetUPLocallyAppliedTest();
            }
               // FirebaseManager.OnRemoteConfigDataFailed += OnFetchRemoteConfigFailed;
        }

        void SetLastFetchedValues()
        {
            for (int i = 0; i < testData.records.Length; i++)
            {
                for (int j = 0; j < testJsonBases.Count; j++)
                {
                    if (testData.records[i].AbTestType== testJsonBases[j].AbTestType)
                    {
                        testJsonBases[j].SetTestData(GetLastRemoteConfigTest(testData.records[i].AbTestType),false);
                        break;
                    }
                }
            }
        }
       

        void OnFetchRemoteConfigSuccess()
        {
            for (int i = 0; i < testJsonBases.Count; i++)
            {
                string testString = FirebaseManager.GetRemoteConfigJsonValue(testJsonBases[i].AbTestType.ToString(),GetDefaultValueOfTest(testJsonBases[i].AbTestType));
                testJsonBases[i].SetTestData(testString,isLocally);
                testJsonBases[i].ApplyLastFetchedTest();
                SetLastRemoteConfigFetched(testJsonBases[i].AbTestType,testString);
            }
        }

        internal void GetSingleTestVAlues(AbTestType type)
        {
            for (int i = 0; i < testData.records.Length; i++)
            {
                if (type == testData.records[i].AbTestType)
                {
                    testJsonBases[i].ApplyLastFetchedTest();
                    return;
                }
            }
        }
        internal string GetDefaultValueOfTest(AbTestType type)
        {
            
            for (int i = 0; i < testData.records.Length; i++)
            {
                if(type== testData.records[i].AbTestType)
                {
                    return testData.records[i].testStrings[0];
                }
            }
            return null;
        }
        
        void SetUPLocallyAppliedTest()
        {
            for (int i = 0; i < testJsonBases.Count; i++)
            {
                string testString = GetLastTestAppliedLocally(testJsonBases[i].AbTestType);
                testJsonBases[i].SetTestData(testString, isLocally);
                testJsonBases[i].ApplyLastFetchedTest();
            }
        }

        public void OnFetchRemoteConfigFailed()
        {
            for (int i = 0; i < testJsonBases.Count; i++)
            {
                testJsonBases[i].ApplyLastFetchedTest();
            }
        }

        public void ChangeFetchingState(bool isLocally)
        {
            SetTestLocally = isLocally;
        }

        public void OnApplyTestLocally(AbTestType testType, string test)
        {
            SetTestLocally = true;
                    SetLastTestAppliedLocally(testType, test);
            for (int i = 0; i < testJsonBases.Count; i++)
            {
                if (testJsonBases[i].AbTestType == testType)
                {
                    testJsonBases[i].SetTestData(test,true);
                    break;
                }

            }
        }


        public AbTestDatum GetAbTestObj(AbTestType testType)
        {
            for (int i = 0; i < testData.records.Length; i++)
            {
                if (testData.records[i].AbTestType == testType)
                {
                    return testData.records[i];
                }

            }

            return new AbTestDatum();
        }

        public string GetAppliedTest(AbTestType type)
        {
            for(int i = 0; i < testJsonBases.Count; i++)
            {
                if(type == testJsonBases[i].AbTestType)
                {
                    if (testJsonBases[i].isTestAppliedLocally)
                    {
                        return GetLastTestAppliedLocally(type);
                    }
                    else
                    {
                        return GetLastRemoteConfigTest(type);
                    }
                }
            }
            return "";
        }
        public string GetTestRemarks(AbTestType type)
        {
            for(int i = 0; i < testJsonBases.Count; i++)
            {
                if(type == testJsonBases[i].AbTestType)
                {
                    return testJsonBases[i].remarks;
                }
            }
            return "";
        }

        bool SetTestLocally
        {
            get
            {
                return PlayerPrefs.GetInt("SetTestLocally", 0) == 1;
            }
            set
            {
                if (value)
                {
                    PlayerPrefs.SetInt("SetTestLocally", 1);
                }
                else
                {
                    PlayerPrefs.SetInt("SetTestLocally", 0);
                }
                isLocally = value;
            }
        }

        void SetLastRemoteConfigFetched(AbTestType type,string value)
        {
            PlayerPrefs.SetString("Fetched_" + type.ToString(), value);
        }

        string GetLastRemoteConfigTest(AbTestType type)
        {
            string value= PlayerPrefs.GetString("Fetched_" + type.ToString(), "");
            if (string.IsNullOrEmpty(value))
            {
                return GetDefaultValueOfTest(type);
            }
            return value;
        }
        void SetLastTestAppliedLocally(AbTestType type,string value)
        {
            PlayerPrefs.SetString("Locally_" + type.ToString(), value);
          
        }

        string GetLastTestAppliedLocally(AbTestType type)
        {
            string value = PlayerPrefs.GetString("Locally_" + type.ToString(), "");
            if (string.IsNullOrEmpty(value))
            {
                return GetDefaultValueOfTest(type);
            }
            return value;
        }

    }

    public static class AbTestListener
    {
        public delegate void AbTestFetched(AbTestType type, TestJsonBase baseTest);
        public static event AbTestFetched OnAbTestFetched;

        public static void InvokeForType(AbTestType type, TestJsonBase baseTest)
        {
            OnAbTestFetched?.Invoke(type,baseTest);
        }
    }

    [Serializable]
    public enum AbTestType
    {
        None,
        Monetization_Test,
        Revenue_Test,
        StarterPack_Test,
        RemoveAds_Test,
        HouseTutorial_Test,
        WeaponSystem_Test,
        MessagingSystem_Test
    }

    [Serializable] 
    public struct AbTestData
    {
        public AbTestDatum[] records;
    }

    [Serializable] public struct AbTestDatum
    {
        public AbTestType AbTestType;
        public string testName;
        [TextArea]
        public string[] testStrings;
    }
}
