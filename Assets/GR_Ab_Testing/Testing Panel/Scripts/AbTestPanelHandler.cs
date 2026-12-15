using System.Collections.Generic;
using GR.AbTesting;
using TMPro;
using UnityEngine;
using UnityEngine.Scripting;
using UnityEngine.UI;
namespace Gr.Abtesting
{
    public class AbTestPanelHandler : MonoBehaviour
    {
        [SerializeField] AbTestManager manager;
        [SerializeField] GameObject fetchingIndicatorOn, fetchingIndicatorOff, restartWarning;
        [SerializeField] TMP_InputField testJson,modifiedJson;
        [SerializeField] TextMeshProUGUI variantNameText,Description;
        [SerializeField] Button applyTestButton;

        [Header ("prefabs and Instantiation")]
        [SerializeField] AbTestSelectionButton prefab;
        [SerializeField] Transform content;

        List<AbTestSelectionButton> selectionButtons= new List<AbTestSelectionButton>();
        List<string> variants= new List<string>();
        AbTestDatum abTestDatum;
        
        int variantIndex;
        void SetUpPrefab()
        {
            for(int i = 0; i < manager.testJsonBases.Count; i++)
            {
                var obj = Instantiate(prefab);
                obj.type = manager.testJsonBases[i].AbTestType;
                obj.abTestPanelHandler = this;
                obj.testName.text = manager.testJsonBases[i].testName;
                obj.transform.SetParent(content.transform);
                obj.gameObject.SetActive(true);
                selectionButtons.Add(obj);
            }
        }

        public void OpenAbTesting()
        {
            gameObject.SetActive(true);
            
                if (selectionButtons.Count == 0)
                    SetUpPrefab();

                OnAbTestSelection(manager.testJsonBases[0].AbTestType);
            
        }

        public void EnableHandlerPanel(bool enable)
        {
            gameObject.SetActive(enable);
            if (enable )
            {
                if( selectionButtons.Count == 0)
                    SetUpPrefab();

                OnAbTestSelection(manager.testJsonBases[0].AbTestType);
            }

        }
        
        public void OnAbTestSelection(AbTestType type)
        {
            for (int i = 0; i < selectionButtons.Count; i++)
            {
                if (selectionButtons[i].type == type)
                {
                    selectionButtons[i].selectionHighlighter.SetActive(true);
                    selectionButtons[i].testName.color= Color.black;
                }
                else
                {
                    selectionButtons[i].selectionHighlighter.SetActive(false);
                    selectionButtons[i].testName.color = Color.white;
                }
            }
            variants.Clear();
            variantIndex = 0;
            fetchingIndicatorOn.SetActive(!manager.isLocally);
            fetchingIndicatorOff.SetActive(manager.isLocally);
            abTestDatum = manager.GetAbTestObj(type);
            applyTestButton.interactable = false;
                SetUPDataOfTestObj();
        }
        List<string> testStrings = new List<string>();
        void SetUPDataOfTestObj()
        {
            testJson.text = "";
            modifiedJson.text = "";
            testStrings.Clear();
            for(int i = 0; i < abTestDatum.testStrings.Length; i++)
            {
                var data = JsonUtility.FromJson<TestJsonBase>(abTestDatum.testStrings[i]);
                variants.Add(data.testVariant);
                testStrings.Add(abTestDatum.testStrings[i]);
            }
           // Debug.Log("Setting Up the Panel");
            string test = manager.GetAppliedTest(abTestDatum.AbTestType);
            var cur = JsonUtility.FromJson<TestJsonBase>(test);
            if (!variants.Contains(cur.testVariant))
            {
                variants.Add(cur.testVariant);
                testStrings.Add(test);
            }
            for(int i = 0; i < variants.Count; i++)
            {
                if (variants[i] == cur.testVariant)
                {
                    variantIndex = i;
                    break;
                }
            }
            testJson.text = FormatJsonForDisplay(test);
            ShowTest(test);
            ShowDescription();
        }
        public void OnlineFetchingStatus()
        {
            manager.ChangeFetchingState(!manager.isLocally);
            fetchingIndicatorOn.SetActive(!manager.isLocally);
            fetchingIndicatorOff.SetActive(manager.isLocally);
        }

        public void ShowTest(string text)
        {
           
            variantNameText.text = variants[variantIndex];
            modifiedJson.text = string.Empty;
            modifiedJson.text = FormatJsonForDisplay(text);
        }

        public void ShowDescription()
        {
                Description.text = manager.GetTestRemarks(abTestDatum.AbTestType);
        }

        public void ChangeVariants(bool isForward)
        {
            if (isForward)
            {
                variantIndex++;
                if (variantIndex >= variants.Count)
                {
                    variantIndex = 0;
                }
            }
            else
            {
                variantIndex--;
                if (variantIndex < 0)
                {
                    variantIndex = variants.Count-1;
                }
            }
            ShowTest(testStrings[variantIndex]);
        }

        public void OnApplyTest()
        {
            manager.OnApplyTestLocally(abTestDatum.AbTestType, modifiedJson.text);
            restartWarning.SetActive(true);
            applyTestButton.interactable = false;
           // ShowDescription();
            testJson.text = modifiedJson.text;
            fetchingIndicatorOn.SetActive(!manager.isLocally);
            fetchingIndicatorOff.SetActive(manager.isLocally);
        }

        public void OnCLickClearTest()
        {
            modifiedJson.text = string.Empty;
            applyTestButton.interactable = false;
        }

        public void OnChangesAppliedToTestJson(string s)
        {
            if (s.Length > 0)
            {
                applyTestButton.interactable = true;
            }
            else
            {
                applyTestButton.interactable = false;
            }
        }
        public static string FormatJsonForDisplay(string json)
        {
            if (string.IsNullOrEmpty(json))
                return string.Empty;

            int indent = 0;
            bool insideString = false;
            System.Text.StringBuilder result = new System.Text.StringBuilder();

            for (int i = 0; i < json.Length; i++)
            {
                char c = json[i];

                if (c == '"' && (i == 0 || json[i - 1] != '\\'))
                {
                    insideString = !insideString;
                    result.Append(c);
                    continue;
                }

                if (insideString)
                {
                    result.Append(c);
                    continue;
                }

                switch (c)
                {
                    case '{':
                    case '[':
                        result.Append(c);
                        result.Append('\n');
                        indent++;
                        result.Append(new string('\t', indent));
                        break;

                    case '}':
                    case ']':
                        result.Append('\n');
                        indent--;
                        result.Append(new string('\t', indent));
                        result.Append(c);
                        break;

                    case ',':
                        result.Append(c);
                        result.Append('\n');
                        result.Append(new string('\t', indent));
                        break;

                    case ':':
                        result.Append(":");
                        break;

                    default:
                        if (!char.IsWhiteSpace(c))
                            result.Append(c);
                        break;
                }
            }

            return result.ToString();
        }

    }
}
