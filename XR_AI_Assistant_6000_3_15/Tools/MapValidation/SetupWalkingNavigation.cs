using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

// One-time scene wiring command for Unity MCP. Stored outside Assets deliberately.
internal class CommandScript : IRunCommand
{
    private TMP_FontAsset font;
    private ColorBlock colors;
    private ExecutionResult output;

    public void Execute(ExecutionResult result)
    {
        output = result;
        var scene = SceneManager.GetActiveScene();
        if (Application.isPlaying || EditorApplication.isCompiling || EditorApplication.isUpdating || scene.isDirty)
            throw new System.InvalidOperationException("Scene must be clean and Editor idle before setup.");
        if (scene.path != "Assets/Scenes/UI Quest Display.unity") throw new System.InvalidOperationException("Wrong scene.");
        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
        if (font == null) throw new System.InvalidOperationException("Existing TMP font is missing.");
        MapSearch search = null;
        foreach (var item in Object.FindObjectsByType<MapSearch>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (item.gameObject.scene == scene) { search = item; break; }
        if (search == null || search.transform.Find("Walking Navigation Panel") != null)
            throw new System.InvalidOperationException("Map missing or walking panel already installed.");
        var root = search.gameObject;
        var priorChildren = new List<GameObject>();
        foreach (Transform child in root.transform) priorChildren.Add(child.gameObject);
        colors = search.submitButton.colors;
        result.RegisterObjectModification(root);
        var navigation = Undo.AddComponent<WalkingNavigation>(root);
        var provider = Undo.AddComponent<WalkingRouteProvider>(root);
        var panel = Rect("Walking Navigation Panel", root.transform, 0, 0, 680, 660);
        panel.gameObject.SetActive(false);
        navigation.navigationPanel = panel.gameObject;
        navigation.inputObjects = priorChildren.ToArray();
        navigation.phone = search.phoneTether;
        navigation.compass = search.spatialAirTag;
        navigation.search = search;
        navigation.provider = provider;
        navigation.titleText = Label("Destination", panel, 0, 292, 620, 46, 27, "Walking directions");
        navigation.instructionText = Label("Next turn", panel, 0, 234, 620, 62, 25, "Review the route before starting");
        var viewport = Rect("Street map", panel, 0, 57, 620, 274);
        navigation.mapView = Undo.AddComponent<RouteMapView>(viewport.gameObject);
        navigation.mapView.tileUrlTemplate = "https://tile.openstreetmap.org/{z}/{x}/{y}.png";
        navigation.detailText = Label("Distance and time", panel, 0, -112, 620, 50, 22, "");
        navigation.statusText = Label("Navigation status", panel, 0, -163, 620, 46, 18, "Keep the phone tracker open.");
        navigation.attributionText = Label("Map attribution", panel, 0, -195, 640, 22, 14,
            "© OpenStreetMap contributors · Routing: Valhalla / TrailSplits");
        navigation.backButton = Button("Back", panel, -237, -237, 146, 44);
        navigation.startButton = Button("Start walking", panel, -79, -237, 146, 44);
        navigation.endButton = Button("End", panel, 79, -237, 146, 44);
        navigation.recalculateButton = Button("Recalculate", panel, 237, -237, 146, 44);
        navigation.orientationButton = Button("North-up preview", panel, -210, -291, 200, 44);
        navigation.zoomOutButton = Button("Zoom −", panel, -48, -291, 102, 44);
        navigation.zoomInButton = Button("Zoom +", panel, 66, -291, 102, 44);
        navigation.creditsButton = Button("Map credits", panel, 220, -291, 180, 44);
        navigation.copyrightButton = Button("Open map copyright", panel, 0, 120, 390, 54);
        navigation.reportMapButton = Button("Report a map issue", panel, 0, 45, 390, 54);
        navigation.providerCreditButton = Button("Routing by TrailSplits", panel, 0, -30, 390, 54);
        navigation.copyrightButton.gameObject.SetActive(false);
        navigation.reportMapButton.gameObject.SetActive(false);
        navigation.providerCreditButton.gameObject.SetActive(false);
        navigation.startLabel = navigation.startButton.GetComponentInChildren<TextMeshProUGUI>();
        navigation.orientationLabel = navigation.orientationButton.GetComponentInChildren<TextMeshProUGUI>();
        result.RegisterObjectModification(search);
        search.walkingNavigation = navigation;
        EditorUtility.SetDirty(search); EditorUtility.SetDirty(navigation); EditorUtility.SetDirty(provider);
        EditorUtility.SetDirty(navigation.mapView);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new System.InvalidOperationException("Scene save failed.");
        result.Log("Saved walking navigation panel and references. Map root transform/rig/input unchanged. Original children: " + priorChildren.Count);
    }

    private RectTransform Rect(string name, Transform parent, float x, float y, float w, float h)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(.5f, .5f);
        rt.anchoredPosition = new Vector2(x, y); rt.sizeDelta = new Vector2(w, h);
        rt.localScale = Vector3.one;
        output.RegisterObjectCreation(go);
        return rt;
    }

    private TextMeshProUGUI Label(string name, Transform parent, float x, float y, float w, float h, float size, string text)
    {
        var rt = Rect(name, parent, x, y, w, h);
        var label = rt.gameObject.AddComponent<TextMeshProUGUI>();
        label.font = font; label.fontSize = size; label.enableAutoSizing = false;
        label.text = text; label.richText = false; label.raycastTarget = false;
        label.color = new Color(.92f, .95f, .97f, 1);
        label.alignment = TextAlignmentOptions.Center;
        label.overflowMode = TextOverflowModes.Ellipsis;
        label.margin = new Vector4(3, 0, 3, 0);
        return label;
    }

    private Button Button(string caption, Transform parent, float x, float y, float w, float h)
    {
        var rt = Rect(caption, parent, x, y, w, h);
        var image = rt.gameObject.AddComponent<UnityEngine.UI.Image>();
        image.color = new Color(.07f, .15f, .21f, 1);
        var button = rt.gameObject.AddComponent<UnityEngine.UI.Button>();
        button.targetGraphic = image; button.colors = colors;
        Label("Label", rt, 0, 0, w - 8, h - 4, 19, caption);
        return button;
    }
}
