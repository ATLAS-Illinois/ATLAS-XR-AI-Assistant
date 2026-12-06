// Execute the full source with Unity MCP Unity_RunCommand in Play Mode.
// Public APIs and actual component enable/disable events only; no network or microphone requests.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using TMPro;

internal class CommandScript : IRunCommand
{
    private readonly List<string> failures = new List<string>();
    private int checks;
    private GameObject fixture;
    private Scene testScene;
    private ExecutionResult result;

    public void Execute(ExecutionResult executionResult)
    {
        result = executionResult;
        if (!Application.isPlaying) { result.LogError("Run Map recovery regression in Play Mode."); return; }
        const string roomPreference = "XR_AI_Assistant.PhoneTracker.LastSuccessfulRoom";
        bool hadRoomPreference = PlayerPrefs.HasKey(roomPreference);
        string savedRoomPreference = PlayerPrefs.GetString(roomPreference, "");
        PlayerPrefs.DeleteKey(roomPreference);
        EventSystem originalEventSystem = EventSystem.current;
        GameObject originalSelection = originalEventSystem != null ? originalEventSystem.currentSelectedGameObject : null;
        MapSearch map = null;
        PhoneTether phone = null;
        try
        {
            CheckRoomParser();
            CheckDestinationParser();
            if (originalEventSystem == null) throw new InvalidOperationException("The running app needs its existing EventSystem.");
            testScene = SceneManager.CreateScene("Map recovery regression " + Guid.NewGuid().ToString("N"));
            fixture = new GameObject("Map recovery regression fixture");
            fixture.SetActive(false);
            fixture.hideFlags = HideFlags.HideAndDontSave;
            SceneManager.MoveGameObjectToScene(fixture, testScene);
            result.RegisterObjectCreation(fixture);
            phone = fixture.AddComponent<PhoneTether>();
            phone.enabled = false; // StartConnection is never called on this disabled fixture.
            map = fixture.AddComponent<MapSearch>();
            SpatialAirTag bearing = fixture.AddComponent<SpatialAirTag>();
            bearing.phoneTether = phone;
            bearing.arrowUI = Child("Arrow", typeof(RectTransform)).GetComponent<RectTransform>();
            bearing.distanceText = Label("Distance");
            map.phoneTether = phone;
            map.spatialAirTag = bearing;
            map.instructionsText = Label("Instructions");
            map.statusText = Label("Status");
            map.placeholderText = Label("Placeholder");
            map.submitButtonLabel = Label("Submit label");
            map.submitButton = Button("Submit");
            map.retryButton = Button("Retry");
            map.changeRoomButton = Button("Change room");
            map.changeDestinationButton = Button("Change destination");
            var microphone = Child("Microphone", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            map.micToggle = microphone.AddComponent<UnityEngine.UI.Toggle>();
            map.micToggle.targetGraphic = microphone.GetComponent<UnityEngine.UI.Image>();
            var inputObject = Child("Input", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            map.searchInput = inputObject.AddComponent<TMP_InputField>();
            var inputText = Label("Input text");
            inputText.transform.SetParent(inputObject.transform, false);
            map.searchInput.textComponent = inputText;
            map.searchInput.textViewport = inputObject.GetComponent<RectTransform>();
            map.searchInput.targetGraphic = inputObject.GetComponent<UnityEngine.UI.Image>();
            // This is an ordinary serialized Inspector reference on the temporary component.
            var serializedMap = new SerializedObject(map);
            serializedMap.FindProperty("dictationExperience").objectReferenceValue = null;
            serializedMap.ApplyModifiedPropertiesWithoutUndo();
            fixture.SetActive(true);
            map.ChangeRoom();
            CheckRecovery(map, phone, bearing, originalEventSystem);
            Check(!phone.enabled && !phone.isSocketOpen && !phone.HasFreshLocation,
                "disabled fixture phone never opens a relay connection or supplies invented live GPS");
        }
        catch (Exception error)
        {
            failures.Add("Harness execution: " + error.GetType().Name);
        }
        finally
        {
            if (map != null) map.enabled = false;
            if (phone != null) phone.ResetConnection();
            if (originalEventSystem != null) originalEventSystem.SetSelectedGameObject(null);
            if (fixture != null) result.DestroyObject(fixture);
            if (testScene.IsValid()) SceneManager.UnloadSceneAsync(testScene);
            EventSystem.current = originalEventSystem;
            if (originalEventSystem != null && originalSelection != null)
                originalEventSystem.SetSelectedGameObject(originalSelection);
            if (hadRoomPreference) PlayerPrefs.SetString(roomPreference, savedRoomPreference);
            else PlayerPrefs.DeleteKey(roomPreference);
            PlayerPrefs.Save();
        }
        foreach (string failure in failures) result.LogError("Map recovery regression failed: " + failure);
        result.Log("Map recovery regression: " + (checks - failures.Count) + "/" + checks +
            " checks passed; " + failures.Count + " failures. Temporary scene and objects removed.");
    }

    private void CheckRoomParser()
    {
        foreach (string input in new[] { "0123", "0 1 2 3", "zero one two three", "oh one two three",
            "01 two three", "zero, one, two, three.", "0123.", "  0, 1, 2, 3. " })
        {
            string code;
            Check(MapSearch.TryNormalizeRoomCode(input, out code) && code == "0123",
                "room normalization preserves exact digits: " + input);
        }
        foreach (string input in new[] { null, "", "123", "12345", "-1234", "+1234", "12.34", "1.234.",
            "0123..", "one two three four five", "one two three four please", "12-34", "１２３４",
            "١٢٣٤", "1e03", "0,1,2,3.4", "oh one two", "...." })
        {
            string code;
            Check(!MapSearch.TryNormalizeRoomCode(input, out code), "inexact room rejected: " + (input ?? "null"));
        }
    }

    private void CheckDestinationParser()
    {
        DestinationPlace place;
        string error;
        var origin = new GeoCoordinate(40.109, -88.227);
        Check(!DestinationSearchData.TrySelectPlace(Envelope("{\"name\":\"Origin\",\"lat\":0,\"lon\":0}"),
            "Origin", origin, true, out place, out error), "model coordinates cannot become a destination");
        Check(!DestinationSearchData.TrySelectPlace("{}", "Union", origin, false, out place, out error),
            "destination parsing needs fresh phone origin");
        Check(!DestinationSearchData.TrySelectPlace("{\"type\":\"FeatureCollection\",\"features\":[]}",
            "Union", origin, true, out place, out error), "empty provider results cannot become a destination");
    }

    private void CheckRecovery(MapSearch map, PhoneTether phone, SpatialAirTag bearing, EventSystem events)
    {
        Check(map.IsWaitingForRoomCode && phone.currentRoomCode == "" && map.searchInput.text == "" &&
            !bearing.HasTarget(), "change room clears old room, input and destination");
        Check(events.currentSelectedGameObject == map.micToggle.gameObject, "room entry starts with local microphone focus");

        map.searchInput.text = "0123";
        map.searchInput.onSubmit.Invoke(map.searchInput.text);
        Check(phone.currentRoomCode == "" && map.IsWaitingForRoomCode,
            "input-field submit does not connect a room or run an action");
        map.submitButton.onClick.Invoke();
        Check(phone.currentRoomCode == "0123" && map.IsWaitingForRoomCode && !phone.HasFreshLocation,
            "explicit Connect stores room but remains in room entry without actual GPS");
        map.searchInput.text = "0456";
        Check(phone.currentRoomCode == "" && map.IsWaitingForRoomCode,
            "editing a pending wrong room cancels its connection");
        map.SubmitInput();
        Check(phone.currentRoomCode == "0456" && map.IsWaitingForRoomCode, "corrected room can be explicitly submitted");

        map.retryButton.Select();
        map.searchInput.text = "0789";
        Check(!map.retryButton.interactable && events.currentSelectedGameObject == map.micToggle.gameObject,
            "editing pending room disables selected Retry and restores local focus");
        map.submitButton.Select();
        map.searchInput.text = "";
        Check(!map.submitButton.interactable && events.currentSelectedGameObject == map.micToggle.gameObject,
            "empty input disables selected Submit and restores local focus");
        map.searchInput.text = "zero, one, two, three.";
        map.SubmitInput();
        Check(phone.currentRoomCode == "0123" && map.searchInput.text == "0123",
            "normal spoken punctuation connects only the normalized four digits");

        map.RetryConnection();
        Check(phone.currentRoomCode == "0123" && !phone.isSocketOpen &&
            events.currentSelectedGameObject == map.micToggle.gameObject,
            "manual Retry preserves room and restores local focus without activating disabled phone");

        bearing.SetTarget(40, -88);
        string retainedText = map.searchInput.text;
        map.enabled = false;
        Check(bearing.HasTarget() && phone.currentRoomCode == "0123", "page close retains existing target and phone room");
        map.changeRoomButton.onClick.Invoke();
        Check(phone.currentRoomCode == "0123" && bearing.HasTarget(),
            "disabled page has no remaining Change room button listener");
        map.SubmitInput();
        Check(phone.currentRoomCode == "0123", "public submission is inert while page is disabled");
        map.enabled = true;
        Check(map.IsWaitingForRoomCode && map.searchInput.text == retainedText &&
            events.currentSelectedGameObject == map.micToggle.gameObject,
            "reopen restores editable room state and local microphone focus");
        map.enabled = false;
        map.enabled = true;
        map.searchInput.text = "0999";
        Check(phone.currentRoomCode == "", "input editing still cancels pending room after repeated reopen");
        map.submitButton.onClick.Invoke();
        Check(phone.currentRoomCode == "0999", "Connect button works after repeated reopen");
        map.changeRoomButton.onClick.Invoke();
        Check(map.IsWaitingForRoomCode && phone.currentRoomCode == "" && map.searchInput.text == "" &&
            !bearing.HasTarget() && !map.HasPendingDestination, "Change room button resets all recoverable state after reopening");

        map.micToggle.isOn = true;
        Check(!map.micToggle.isOn && map.instructionsText.text.Contains("Speech input is unavailable"),
            "missing fixture dictation yields a recoverable message without microphone activation");
        bearing.SetTarget(0, 0);
        map.ChangeDestination();
        Check(!bearing.HasTarget() && !map.HasPendingDestination && map.searchInput.text == "" &&
            events.currentSelectedGameObject == map.micToggle.gameObject,
            "Change destination clears old guidance and restores input focus");
        Check(!map.statusText.richText && !map.instructionsText.richText && !map.searchInput.richText,
            "external destination and transcription text cannot inject TMP rich-text markup");
    }

    private GameObject Child(string name, params Type[] components)
    {
        var child = new GameObject(name, components);
        SceneManager.MoveGameObjectToScene(child, testScene);
        child.transform.SetParent(fixture.transform, false);
        result.RegisterObjectCreation(child);
        return child;
    }
    private TextMeshProUGUI Label(string name) => Child(name, typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
    private UnityEngine.UI.Button Button(string name)
    {
        var go = Child(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
        var button = go.AddComponent<UnityEngine.UI.Button>();
        button.targetGraphic = go.GetComponent<UnityEngine.UI.Image>();
        button.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.Explicit };
        return button;
    }
    private void Check(bool value, string scenario) { checks++; if (!value) failures.Add(scenario); }
    private static string Escape(string text) => text.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n").Replace("\r", "\\r");
    private static string Envelope(string text) => "{\"candidates\":[{\"content\":{\"parts\":[{\"text\":\"" + Escape(text) + "\"}]}}]}";
}
