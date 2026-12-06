// Run this file's full contents with Unity MCP Unity_RunCommand after compilation completes.
// Public API checks only: no reflection, nonpublic access, external I/O, or new test package.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

internal class CommandScript : IRunCommand
{
    private readonly List<string> failures = new List<string>();
    private int assertions;
    private bool harnessFailed;

    public void Execute(ExecutionResult result)
    {
        Scene preview = EditorSceneManager.NewPreviewScene();
        GameObject fixture = null;
        try
        {
            CheckRoomCodes();
            CheckAccuracy();
            fixture = new GameObject("Map public API regression fixture");
            fixture.SetActive(false);
            fixture.hideFlags = HideFlags.HideAndDontSave;
            SceneManager.MoveGameObjectToScene(fixture, preview);
            result.RegisterObjectCreation(fixture);

            // Keep the whole fixture inactive and the tether disabled throughout. Public
            // ConnectToRelay/RetryConnection can then exercise room state without starting
            // a socket or activating Awake/OnEnable. No credential access is needed.
            PhoneTether tether = fixture.AddComponent<PhoneTether>();
            tether.enabled = false;
            CheckRoomRecovery(tether);

            GameObject bearingObject = CreateChild(result, preview, fixture, "Bearing");
            SpatialAirTag bearing = bearingObject.AddComponent<SpatialAirTag>();
            bearing.phoneTether = tether;
            GameObject arrowObject = CreateChild(result, preview, bearingObject, "Arrow", typeof(RectTransform));
            bearing.arrowUI = arrowObject.GetComponent<RectTransform>();
            GameObject labelObject = CreateChild(result, preview, bearingObject, "Distance", typeof(RectTransform));
            bearing.distanceText = labelObject.AddComponent<TMPro.TextMeshProUGUI>();
            bearing.distanceText.text = string.Empty;
            CheckDestinationRecovery(tether, bearing);
        }
        catch (Exception exception)
        {
            harnessFailed = true;
            result.LogError("Map public API harness could not complete: " + exception.GetType().Name);
        }
        finally
        {
            if (fixture != null) result.DestroyObject(fixture);
            if (preview.IsValid()) EditorSceneManager.ClosePreviewScene(preview);
        }

        foreach (string failure in failures) result.LogError("Map public API regression failed: " + failure);
        result.Log("Phone/bearing public API regression: " + (assertions - failures.Count) + "/" + assertions +
            " checks passed; " + failures.Count + " failed assertions; harness completed=" + !harnessFailed +
            ". Temporary objects and preview scene removed. No network or sensor data was used.");
    }

    private void CheckRoomCodes()
    {
        Check(PhoneTether.IsValidRoomCode("1234"), "four ASCII digits accepted");
        Check(PhoneTether.IsValidRoomCode("0000"), "leading zeroes preserved");
        foreach (string value in new[] { null, "", "123", "12345", "1 23", "1234 ", "ABCD", "１２３４", "١٢٣٤" })
            Check(!PhoneTether.IsValidRoomCode(value), "non-four-ASCII-digit room rejected: " + (value ?? "null"));
    }

    private void CheckAccuracy()
    {
        Check(PhoneTether.IsAccuracyUsable(float.NaN), "legacy companion accuracy remains compatible");
        Check(PhoneTether.IsAccuracyUsable(0), "zero reported error accepted");
        Check(PhoneTether.IsAccuracyUsable(12), "normal outdoor accuracy accepted");
        Check(PhoneTether.IsAccuracyUsable(50), "50 metre boundary accepted");
        Check(!PhoneTether.IsAccuracyUsable(50.01f), "poor known accuracy rejected");
        Check(!PhoneTether.IsAccuracyUsable(1000), "indoor kilometre-scale fix rejected");
        Check(!PhoneTether.IsAccuracyUsable(-1), "negative accuracy rejected");
        Check(!PhoneTether.IsAccuracyUsable(float.PositiveInfinity), "infinite accuracy rejected");
        Check(!PhoneTether.IsAccuracyUsable(float.NegativeInfinity), "negative infinite accuracy rejected");
    }

    private void CheckRoomRecovery(PhoneTether tether)
    {
        Check(!tether.isActiveAndEnabled, "network fixture remains inactive and disabled");
        tether.ConnectToRelay("1234");
        Check(tether.currentRoomCode == "1234", "valid room request is retained");
        Check(!tether.isSocketOpen && !tether.IsConnecting && !tether.isReceivingData,
            "request while disabled cannot open a socket or report live phone data");
        tether.ConnectToRelay("12x4");
        Check(tether.currentRoomCode == "1234", "invalid correction does not replace the valid retained room");
        Check(!string.IsNullOrEmpty(tether.lastNetworkMessage), "invalid room has actionable status text");

        tether.ConnectToRelay("5678");
        Check(tether.currentRoomCode == "5678", "incorrect room can be replaced by a corrected room");
        tether.RetryConnection();
        Check(tether.currentRoomCode == "5678" && !tether.isSocketOpen,
            "retry preserves the chosen room without opening a socket while disabled");
        tether.ResetConnection();
        Check(tether.currentRoomCode == "" && tether.State == PhoneTether.ConnectionState.Idle && !tether.IsConnecting,
            "reset returns to idle with editable empty room");
        Check(!tether.isSocketOpen && !tether.isReceivingData && !tether.HasFreshLocation && !tether.HasFreshHeading,
            "reset cannot retain a live socket or fresh sensor flags");
        Check(tether.currentLat == 0 && tether.currentLon == 0 && tether.currentHeading == 0 &&
            float.IsPositiveInfinity(tether.SecondsSinceLastSample), "reset clears coordinates and sample age");
        tether.RetryConnection();
        Check(tether.currentRoomCode == "" && tether.State == PhoneTether.ConnectionState.Idle && !tether.IsConnecting,
            "retry without a room stays in room entry");
        tether.ConnectToRelay("0042");
        Check(tether.currentRoomCode == "0042", "new room can be entered after reset including leading zeroes");
        tether.ResetConnection();
    }

    private void CheckDestinationRecovery(PhoneTether tether, SpatialAirTag bearing)
    {
        Check(bearing.orientation == SpatialAirTag.BearingOrientation.NorthUp,
            "bearing defaults to north-up rather than uncalibrated phone-relative orientation");
        Check(!bearing.HasTarget(), "new bearing starts without an invented destination");
        bearing.SetTarget(0, 0);
        Check(bearing.HasTarget() && bearing.targetLat == 0 && bearing.targetLon == 0,
            "explicit zero-coordinate destination is accepted");
        Check(!bearing.arrowUI.gameObject.activeSelf && bearing.distanceText.text == "" && !tether.HasFreshLocation,
            "new destination does not immediately display an unverified arrow or distance without GPS");
        bearing.SetTarget(40.1f, -88.2f);
        Check(bearing.HasTarget() && bearing.targetLat == 40.1f && bearing.targetLon == -88.2f,
            "destination can be replaced with corrected coordinates");
        bearing.SetTarget(-90, 180);
        Check(bearing.HasTarget(), "valid coordinate boundaries accepted");

        float[,] invalidTargets =
        {
            { float.NaN, 0 }, { float.PositiveInfinity, 0 }, { 0, float.NegativeInfinity },
            { 91, 0 }, { -91, 0 }, { 0, 181 }, { 0, -181 }
        };
        for (int i = 0; i < invalidTargets.GetLength(0); i++)
        {
            bearing.SetTarget(1, 2);
            bearing.SetTarget(invalidTargets[i, 0], invalidTargets[i, 1]);
            Check(!bearing.HasTarget() && !bearing.arrowUI.gameObject.activeSelf,
                "invalid destination clears the target and hides its arrow " + i);
        }

        bearing.SetTarget(1, 2);
        bearing.arrowUI.gameObject.SetActive(true);
        bearing.distanceText.text = "Previous result";
        bearing.SetTarget(3, 4);
        Check(bearing.HasTarget() && !bearing.arrowUI.gameObject.activeSelf && bearing.distanceText.text == "",
            "correcting destination immediately clears the previous arrow and distance");
        bearing.arrowUI.gameObject.SetActive(true);
        bearing.distanceText.text = "Previous result";
        bearing.ClearTarget();
        Check(!bearing.HasTarget() && bearing.targetLat == 0 && bearing.targetLon == 0 &&
            !bearing.arrowUI.gameObject.activeSelf && bearing.distanceText.text == "",
            "clear destination removes prior coordinates and visible result immediately");
        bearing.SetTarget(0, 0);
        Check(bearing.HasTarget(), "destination can be re-entered after clear");
        bearing.ClearTarget();
    }

    private void Check(bool condition, string scenario)
    {
        assertions++;
        if (!condition) failures.Add(scenario);
    }

    private static GameObject CreateChild(ExecutionResult result, Scene scene, GameObject parent, string name, params Type[] components)
    {
        GameObject child = new GameObject(name, components);
        SceneManager.MoveGameObjectToScene(child, scene);
        child.transform.SetParent(parent.transform, false);
        result.RegisterObjectCreation(child);
        return child;
    }
}
