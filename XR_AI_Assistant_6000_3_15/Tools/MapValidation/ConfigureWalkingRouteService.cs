using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using TMPro;

internal class CommandScript : IRunCommand
{
    public void Execute(ExecutionResult r)
    {
        var scene = SceneManager.GetActiveScene();
        if (Application.isPlaying || scene.isDirty || EditorApplication.isCompiling || EditorApplication.isUpdating)
            throw new System.InvalidOperationException("Wait for a clean idle Editor before updating the route service.");
        WalkingNavigation nav = null;
        foreach (var n in Object.FindObjectsByType<WalkingNavigation>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (n.gameObject.scene == scene) { nav = n; break; }
        if (nav == null) throw new System.InvalidOperationException("Walking navigation is not installed in this scene.");
        r.RegisterObjectModification(nav); r.RegisterObjectModification(nav.provider);
        var providerSettings = new SerializedObject(nav.provider);
        providerSettings.FindProperty("routeEndpoint").stringValue = "https://api.trailsplits.com/route/v1";
        providerSettings.ApplyModifiedProperties();
        r.RegisterObjectModification(nav.copyrightButton.transform);
        r.RegisterObjectModification(nav.reportMapButton.transform);
        ((RectTransform)nav.copyrightButton.transform).anchoredPosition = new Vector2(0, 120);
        ((RectTransform)nav.reportMapButton.transform).anchoredPosition = new Vector2(0, 45);
        if (nav.providerCreditButton == null)
        {
            var credit = Object.Instantiate(nav.copyrightButton.gameObject, nav.navigationPanel.transform);
            credit.name = "Routing by TrailSplits"; credit.SetActive(false);
            r.RegisterObjectCreation(credit);
            nav.providerCreditButton = credit.GetComponent<UnityEngine.UI.Button>();
            ((RectTransform)credit.transform).anchoredPosition = new Vector2(0, -30);
            credit.GetComponentInChildren<TextMeshProUGUI>(true).text = "Routing by TrailSplits";
        }
        r.RegisterObjectModification(nav.attributionText);
        nav.attributionText.text = "© OpenStreetMap contributors · Routing: Valhalla / TrailSplits";
        EditorUtility.SetDirty(nav); EditorUtility.SetDirty(nav.provider);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new System.InvalidOperationException("Scene save failed.");
        r.Log("Saved compatible pedestrian service and accessible provider attribution. No project settings or packages changed.");
    }
}
