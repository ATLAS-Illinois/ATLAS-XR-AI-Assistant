// Execute through Unity_RunCommand in Play Mode. No relay requests or real sensor data.
using System;
using UnityEngine;
using UnityEngine.SceneManagement;

internal class CommandScript : IRunCommand
{
    public void Execute(ExecutionResult result)
    {
        if (!Application.isPlaying) { result.LogError("Run phone pairing checks in Play Mode."); return; }
        const string preference = "XR_AI_Assistant.PhoneTracker.LastSuccessfulRoom";
        bool hadPreference = PlayerPrefs.HasKey(preference);
        string previousRoom = PlayerPrefs.GetString(preference, "");
        Scene fixtureScene = SceneManager.CreateScene("Phone pairing regression " + Guid.NewGuid().ToString("N"));
        int checks = 0, failures = 0;
        Action<bool, string> check = (condition, label) =>
        {
            checks++;
            if (!condition) { failures++; result.LogError("Phone pairing failed: " + label); }
        };
        Func<string, PhoneTether> fixture = name =>
        {
            var root = new GameObject(name);
            root.hideFlags = HideFlags.HideAndDontSave;
            root.SetActive(false);
            SceneManager.MoveGameObjectToScene(root, fixtureScene);
            result.RegisterObjectCreation(root);
            var phone = root.AddComponent<PhoneTether>();
            phone.enabled = false; // Awake loads preferences; OnEnable cannot connect.
            return phone;
        };
        try
        {
            PlayerPrefs.SetString(preference, "0123");
            var restored = fixture("Restored room fixture");
            restored.gameObject.SetActive(true);
            check(restored.currentRoomCode == "0123", "successful room survives a fresh component lifecycle");
            check(!restored.HasFreshLocation && !restored.HasUsableLocation && !restored.isSocketOpen,
                "remembered room never invents GPS or opens a disabled socket");
            restored.ConnectToRelay("4567");
            check(restored.currentRoomCode == "4567", "manual room replaces restored room");
            check(PlayerPrefs.GetString(preference) == "0123", "unverified room is not persisted");
            restored.ResetConnection();
            check(restored.currentRoomCode == "" && !PlayerPrefs.HasKey(preference), "Change room clears persisted pairing");

            PlayerPrefs.SetString(preference, "invalid-room");
            var invalid = fixture("Malformed preference fixture");
            invalid.gameObject.SetActive(true);
            check(invalid.currentRoomCode == "", "malformed stored room is ignored");
            check(!invalid.isSocketOpen && !invalid.HasFreshLocation, "invalid preference never opens relay");

            PlayerPrefs.SetString(preference, "0123");
            var selected = fixture("Preselected room fixture");
            selected.ConnectToRelay("7890");
            selected.gameObject.SetActive(true);
            check(selected.currentRoomCode == "7890", "explicit pre-Awake room takes precedence over saved room");
            check(PlayerPrefs.GetString(preference) == "0123", "pre-Awake selection is not remembered without a fresh fix");
            check(!selected.isSocketOpen && !selected.HasUsableLocation, "all fixtures remain offline");
        }
        catch (Exception exception)
        {
            failures++;
            result.LogError("Phone pairing harness failed: " + exception.GetType().Name);
        }
        finally
        {
            foreach (var root in fixtureScene.GetRootGameObjects()) result.DestroyObject(root);
            SceneManager.UnloadSceneAsync(fixtureScene);
            if (hadPreference) PlayerPrefs.SetString(preference, previousRoom);
            else PlayerPrefs.DeleteKey(preference);
            PlayerPrefs.Save();
        }
        result.Log("Phone pairing persistence: " + (checks - failures) + "/" + checks + " checks passed; " + failures + " failures. Original preferences restored.");
    }
}
