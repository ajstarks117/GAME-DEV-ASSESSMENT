using UnityEngine;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class EpilepsyWarningGenerator : MonoBehaviour
{
#if UNITY_EDITOR
    [ContextMenu("Generate Warning UI")]
    public void GenerateUI()
    {
        // 1. Create Canvas
        GameObject canvasObj = new GameObject("EpilepsyWarningCanvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasObj.AddComponent<CanvasScaler>();
        canvasObj.AddComponent<GraphicRaycaster>();
        
        // Ensure it persists or is set up correctly in the scene
        canvasObj.transform.SetParent(this.transform);

        // 2. Create Background (Black)
        GameObject bgObj = new GameObject("Background");
        bgObj.transform.SetParent(canvasObj.transform, false);
        Image bgImage = bgObj.AddComponent<Image>();
        bgImage.color = Color.black;
        RectTransform bgRect = bgImage.rectTransform;
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.sizeDelta = Vector2.zero; // Fill parent

        // 3. Create Content Container (for Fading)
        GameObject contentObj = new GameObject("Content");
        contentObj.transform.SetParent(canvasObj.transform, false);
        RectTransform contentRect = contentObj.AddComponent<RectTransform>();
        contentRect.anchorMin = Vector2.zero;
        contentRect.anchorMax = Vector2.one;
        contentRect.sizeDelta = Vector2.zero;
        
        CanvasGroup cg = contentObj.AddComponent<CanvasGroup>();
        cg.alpha = 0f; // Start invisible

        // 4. Create Warning Title
        GameObject titleObj = new GameObject("WarningTitle");
        titleObj.transform.SetParent(contentObj.transform, false);
        Text titleText = titleObj.AddComponent<Text>();
        titleText.text = "WARNING: READ BEFORE PLAYING";
        // Try to load standard font
        titleText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        titleText.fontSize = 48;
        titleText.alignment = TextAnchor.MiddleCenter;
        titleText.color = Color.red;
        titleText.rectTransform.anchorMin = new Vector2(0, 0.7f);
        titleText.rectTransform.anchorMax = new Vector2(1, 0.9f);
        titleText.rectTransform.offsetMin = Vector2.zero;
        titleText.rectTransform.offsetMax = Vector2.zero;

        // 5. Create Warning Body
        GameObject bodyObj = new GameObject("WarningBody");
        bodyObj.transform.SetParent(contentObj.transform, false);
        Text bodyText = bodyObj.AddComponent<Text>();
        bodyText.text = "A very small percentage of individuals may experience epileptic seizures when exposed to certain light patterns or flashing lights. Exposure to certain patterns or backgrounds on a computer screen, or while playing video games, may induce an epileptic seizure in these individuals.\n\nIf you have an epileptic condition, consult your physician prior to playing. If you experience any of the following symptoms while playing -- dizziness, altered vision, eye or muscle twitches, loss of awareness, disorientation, any involuntary movement, or convulsions -- IMMEDIATELY discontinue use and consult your physician.";
        bodyText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        bodyText.fontSize = 24;
        bodyText.alignment = TextAnchor.UpperCenter;
        bodyText.color = Color.white;
        bodyText.rectTransform.anchorMin = new Vector2(0.1f, 0.1f);
        bodyText.rectTransform.anchorMax = new Vector2(0.9f, 0.7f);
        bodyText.rectTransform.offsetMin = Vector2.zero;
        bodyText.rectTransform.offsetMax = Vector2.zero;

        // 6. Setup Controller
        EpilepsyWarningController controller = gameObject.GetComponent<EpilepsyWarningController>();
        if (controller == null)
        {
            controller = gameObject.AddComponent<EpilepsyWarningController>();
        }
        
        // Link the CanvasGroup to the Controller
        SerializedObject so = new SerializedObject(controller);
        SerializedProperty prop = so.FindProperty("contentCanvasGroup");
        if (prop != null)
        {
            prop.objectReferenceValue = cg;
            so.ApplyModifiedProperties();
        }

        Debug.Log("Epilepsy Warning UI Generated! You may want to assign a nice font to the Text components.");
        Undo.RegisterCreatedObjectUndo(canvasObj, "Create Epilepsy UI");
        Undo.RegisterCompleteObjectUndo(gameObject, "Setup Controller");
    }
#endif
}
