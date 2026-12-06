// Execute the complete source through Unity MCP Unity_RunCommand in Play Mode.
// Public API and lifecycle checks only. No reflection, socket, route, tile, or microphone requests.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using TMPro;

internal class CommandScript : IRunCommand
{
    private readonly List<string> failures = new List<string>();
    private int checks;
    private ExecutionResult result;
    private GameObject root, page;
    private Scene testScene;
    private PhoneTether phone;
    private MapSearch search;
    private WalkingNavigation walking;
    private SpatialAirTag compass;
    private UnityEngine.UI.Button outsideButton;
    private EventSystem events;

    public void Execute(ExecutionResult executionResult)
    {
        result = executionResult;
        if (!Application.isPlaying) { result.LogError("Run walking navigation regression in Play Mode."); return; }
        const string roomPreference = "XR_AI_Assistant.PhoneTracker.LastSuccessfulRoom";
        bool hadRoomPreference = PlayerPrefs.HasKey(roomPreference);
        string savedRoomPreference = PlayerPrefs.GetString(roomPreference, "");
        PlayerPrefs.DeleteKey(roomPreference);
        events = EventSystem.current;
        GameObject previousSelection = events != null ? events.currentSelectedGameObject : null;
        try
        {
            if (events == null) throw new InvalidOperationException("Reuse the running scene's EventSystem.");
            BuildFixture();
            CheckInitialState();
            CheckOfflinePreview();
            CheckFocusAndLifecycle();
            CheckRecovery();
            CheckInvalidAndDetachedStates();
            Check(!phone.enabled && !phone.isSocketOpen && !phone.HasFreshLocation,
                "disabled fixture phone never creates a live relay or invented GPS");
            Check(walking.provider == null && walking.mapView == null,
                "offline fixture has no external route or tile provider");
        }
        catch (Exception exception)
        {
            failures.Add("Harness execution: " + exception.GetType().Name);
        }
        finally
        {
            if (search != null) search.enabled = false;
            if (walking != null) walking.enabled = false;
            if (phone != null) phone.ResetConnection();
            if (events != null) events.SetSelectedGameObject(null);
            if (root != null) result.DestroyObject(root);
            if (testScene.IsValid()) SceneManager.UnloadSceneAsync(testScene);
            EventSystem.current = events;
            if (events != null && previousSelection != null) events.SetSelectedGameObject(previousSelection);
            if (hadRoomPreference) PlayerPrefs.SetString(roomPreference, savedRoomPreference);
            else PlayerPrefs.DeleteKey(roomPreference);
            PlayerPrefs.Save();
        }
        foreach (string failure in failures) result.LogError("Walking navigation regression failed: " + failure);
        result.Log("Walking navigation regression: " + (checks - failures.Count) + "/" + checks +
            " checks passed; " + failures.Count + " failures. Temporary objects removed; original selection restored.");
    }

    private void BuildFixture()
    {
        testScene = SceneManager.CreateScene("Walking navigation regression " + Guid.NewGuid().ToString("N"));
        root = new GameObject("Walking navigation fixture");
        root.hideFlags = HideFlags.HideAndDontSave;
        SceneManager.MoveGameObjectToScene(root, testScene);
        result.RegisterObjectCreation(root);
        page = Child(root, "Map page");
        page.SetActive(false);
        var selection = page.AddComponent<SelectOnEnable>();
        outsideButton = Button(root, "Outside page focus");
        phone = page.AddComponent<PhoneTether>();
        phone.enabled = false;
        search = page.AddComponent<MapSearch>();
        compass = page.AddComponent<SpatialAirTag>();
        walking = page.AddComponent<WalkingNavigation>();
        GameObject inputs = Child(page, "Search controls");
        GameObject panel = Child(page, "Navigation panel");
        panel.SetActive(false);
        search.phoneTether = phone;
        search.spatialAirTag = compass;
        search.walkingNavigation = walking;
        search.statusText = Label(inputs, "Search status");
        search.instructionsText = Label(inputs, "Search instructions");
        search.placeholderText = Label(inputs, "Placeholder");
        search.submitButtonLabel = Label(inputs, "Submit label");
        search.submitButton = Button(inputs, "Submit");
        search.retryButton = Button(inputs, "Retry");
        search.changeRoomButton = Button(inputs, "Change room");
        search.changeDestinationButton = Button(inputs, "Change destination");
        GameObject microphone = Child(inputs, "Microphone", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        search.micToggle = microphone.AddComponent<UnityEngine.UI.Toggle>();
        search.micToggle.targetGraphic = microphone.GetComponent<UnityEngine.UI.Image>();
        GameObject input = Child(inputs, "Input", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        search.searchInput = input.AddComponent<TMP_InputField>();
        search.searchInput.textComponent = Label(input, "Input text");
        search.searchInput.textViewport = input.GetComponent<RectTransform>();
        search.searchInput.targetGraphic = input.GetComponent<UnityEngine.UI.Image>();
        compass.phoneTether = phone;
        compass.arrowUI = Child(inputs, "Arrow", typeof(RectTransform)).GetComponent<RectTransform>();
        compass.distanceText = Label(inputs, "Distance");
        walking.phone = phone;
        walking.search = search;
        walking.compass = compass;
        walking.navigationPanel = panel;
        walking.inputObjects = new[] { inputs };
        walking.titleText = Label(panel, "Destination");
        walking.instructionText = Label(panel, "Instruction");
        walking.detailText = Label(panel, "Detail");
        walking.statusText = Label(panel, "Navigation status");
        walking.attributionText = Label(panel, "Attribution");
        walking.startLabel = Label(panel, "Start label");
        walking.orientationLabel = Label(panel, "Orientation label");
        walking.startButton = Button(panel, "Start");
        walking.endButton = Button(panel, "End");
        walking.backButton = Button(panel, "Back");
        walking.recalculateButton = Button(panel, "Recalculate");
        walking.orientationButton = Button(panel, "Orientation");
        walking.zoomInButton = Button(panel, "Zoom in");
        walking.zoomOutButton = Button(panel, "Zoom out");
        walking.creditsButton = Button(panel, "Credits");
        // The real Map page has a SelectOnEnable component for first activation focus.
        var serializedSelection = new SerializedObject(selection);
        serializedSelection.FindProperty("target").objectReferenceValue = search.micToggle;
        serializedSelection.ApplyModifiedPropertiesWithoutUndo();
        // Phone stays disabled, and default null provider/mapView/dictation references prevent I/O.
        page.SetActive(true);
    }

    private void CheckInitialState()
    {
        Check(!walking.HasDestination && !walking.HasRoute && !walking.IsNavigating && !walking.IsLoading,
            "new page has no route or navigation session");
        Check(!walking.IsShowing && search.micToggle.gameObject.activeInHierarchy,
            "new page presents existing search controls");
        Check(events.currentSelectedGameObject == search.micToggle.gameObject,
            "new page retains initial microphone focus");
        walking.Show();
        Check(!walking.IsShowing, "Show without a destination does not open an empty panel");
        walking.StartNavigation();
        Check(!walking.IsNavigating, "Start without a route does nothing");
    }

    private void CheckOfflinePreview()
    {
        walking.PreviewDestination(40.11f, -88.22f, "<b>Test destination</b>");
        Check(walking.HasDestination && walking.IsShowing, "valid confirmed destination opens preview");
        Check(!walking.HasRoute && !walking.IsLoading && !walking.IsNavigating,
            "missing phone location never fabricates or requests a route");
        Check(!search.micToggle.gameObject.activeInHierarchy && !compass.enabled,
            "preview hides existing input and compass while shown");
        Check(walking.titleText.text == "<b>Test destination</b>" && !walking.titleText.richText,
            "external destination name is displayed as plain text");
        Check(!walking.startButton.interactable && !walking.recalculateButton.interactable,
            "no fresh GPS disables Start and Recalculate");
        Check(events.currentSelectedGameObject == walking.backButton.gameObject,
            "offline preview focuses Back for connection recovery");
        Check(walking.statusText.text.IndexOf("location", StringComparison.OrdinalIgnoreCase) >= 0,
            "offline preview explains missing location");
        walking.StartNavigation();
        Check(!walking.IsNavigating, "public Start refuses offline route-less preview");
        walking.ToggleCredits();
        Check(walking.instructionText.text.Contains("OpenStreetMap"), "credits show map source attribution");
        walking.ToggleCredits();
        Check(!walking.instructionText.text.Contains("Map data:"), "credits toggle returns to route state");
        walking.ZoomIn();
        walking.ZoomOut();
        Check(!walking.IsLoading, "missing map view makes zoom safe without external I/O");
    }

    private void CheckFocusAndLifecycle()
    {
        walking.backButton.onClick.Invoke();
        Check(!walking.IsShowing && search.micToggle.gameObject.activeInHierarchy && compass.enabled,
            "Back restores search and existing compass");
        Check(walking.HasDestination && events.currentSelectedGameObject == search.micToggle.gameObject,
            "Back preserves destination and focuses connection controls");
        outsideButton.Select();
        walking.ClearDestination();
        Check(!walking.HasDestination && !walking.HasRoute && !walking.IsShowing,
            "clear removes destination and preview");
        Check(events.currentSelectedGameObject == outsideButton.gameObject,
            "clearing an already hidden preview does not steal unrelated focus");
        walking.PreviewDestination(40.11f, -88.22f, "Lifecycle destination");
        Check(!walking.orientationButton.interactable && walking.orientationLabel.text == "North-up preview",
            "preview orientation stays north-up");
        walking.creditsButton.onClick.Invoke();
        Check(walking.instructionText.text.Contains("Map data:"), "credits button changes exactly once");
        page.SetActive(false);
        Check(!walking.IsShowing && !walking.IsLoading, "hidden page is not reported as visible or loading");
        outsideButton.Select();
        Check(events.currentSelectedGameObject == outsideButton.gameObject, "outside focus remains usable while page is closed");
        page.SetActive(true);
        Check(walking.IsShowing && walking.HasDestination && !walking.IsNavigating,
            "page reopen restores retained preview safely");
        Check(!search.micToggle.gameObject.activeInHierarchy && events.currentSelectedGameObject == walking.backButton.gameObject,
            "page reopen keeps focus on visible navigation controls");
        Check(walking.instructionText.text.Contains("Map data:"), "credits view survives page reopen");
        walking.creditsButton.onClick.Invoke();
        Check(!walking.instructionText.text.Contains("Map data:"), "reopen does not duplicate credits listeners");
        page.SetActive(false);
        page.SetActive(true);
        walking.creditsButton.onClick.Invoke();
        Check(walking.instructionText.text.Contains("Map data:"), "repeated reopen keeps a single credits listener");
        walking.backButton.onClick.Invoke();
        Check(!walking.IsShowing && search.micToggle.gameObject.activeInHierarchy, "Back still works after repeated reopen");
    }

    private void CheckRecovery()
    {
        search.ChangeRoom();
        search.searchInput.text = "123";
        search.SubmitInput();
        Check(search.IsWaitingForRoomCode && phone.currentRoomCode == "", "invalid room never pairs");
        search.searchInput.text = "0123";
        search.SubmitInput();
        Check(search.IsWaitingForRoomCode && phone.currentRoomCode == "0123" && !phone.isSocketOpen,
            "room review stores exact code but disabled phone never connects");
        walking.PreviewDestination(40.11f, -88.22f, "Retained destination");
        walking.BackToSearch();
        search.RetryConnection();
        Check(phone.currentRoomCode == "0123" && walking.HasDestination,
            "retry retains selected room and destination");
        search.ChangeDestination();
        Check(!walking.HasDestination && !walking.HasRoute && !walking.IsShowing && phone.currentRoomCode == "0123",
            "Change destination clears route without forgetting room");
        walking.PreviewDestination(40.11f, -88.22f, "Room reset destination");
        walking.BackToSearch();
        search.changeRoomButton.onClick.Invoke();
        Check(!walking.HasDestination && phone.currentRoomCode == "" && search.IsWaitingForRoomCode,
            "Change room button resets pairing and walking destination together");
        Check(search.searchInput.text == "" && events.currentSelectedGameObject == search.micToggle.gameObject,
            "room reset restores editable empty input and microphone focus");
    }

    private void CheckInvalidAndDetachedStates()
    {
        outsideButton.Select();
        walking.PreviewDestination(float.NaN, 0, "Invalid");
        Check(!walking.HasDestination && !walking.IsShowing, "invalid coordinates cannot open a preview");
        Check(events.currentSelectedGameObject == outsideButton.gameObject, "rejected hidden destination does not steal focus");
        walking.PreviewDestination(91, 0, "Invalid");
        Check(!walking.HasDestination, "out-of-range latitude rejected");
        walking.PreviewDestination(0, 181, "Invalid");
        Check(!walking.HasDestination, "out-of-range longitude rejected");
        walking.PreviewDestination(0, 0, "");
        Check(walking.HasDestination && walking.titleText.text == "Destination", "zero coordinates and fallback name are valid");
        walking.phone = null;
        walking.Recalculate();
        Check(!walking.IsLoading && !walking.HasRoute, "missing phone remains in recoverable offline state");
        walking.phone = phone;
        walking.ClearDestination();
        walking.Recalculate();
        Check(!walking.HasDestination && !walking.IsLoading, "Recalculate with no destination is harmless");
    }

    private GameObject Child(GameObject parent, string name, params Type[] types)
    {
        var child = new GameObject(name, types);
        child.transform.SetParent(parent.transform, false);
        result.RegisterObjectCreation(child);
        return child;
    }

    private TextMeshProUGUI Label(GameObject parent, string name) => Child(parent, name, typeof(RectTransform)).AddComponent<TextMeshProUGUI>();

    private UnityEngine.UI.Button Button(GameObject parent, string name)
    {
        GameObject child = Child(parent, name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
        var button = child.AddComponent<UnityEngine.UI.Button>();
        button.targetGraphic = child.GetComponent<UnityEngine.UI.Image>();
        return button;
    }

    private void Check(bool condition, string message)
    {
        checks++;
        if (!condition) failures.Add(message);
    }
}
