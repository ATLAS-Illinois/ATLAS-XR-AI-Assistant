using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using System.IO;

internal class CommandScript : IRunCommand
{
    public void Execute(ExecutionResult r)
    {
        var map = Object.FindFirstObjectByType<MapSearch>();
        if (!Application.isPlaying || map == null) throw new System.InvalidOperationException("Active Map in Play Mode required.");
        var nav = map.walkingNavigation;
        var view = nav.mapView;
        var graphic = view.GetComponentInChildren<RouteMapGraphic>();
        Canvas.ForceUpdateCanvases();
        if (graphic == null || graphic.GetComponent<CanvasRenderer>() == null) throw new System.InvalidOperationException("Missing route renderer.");
        var mesh = graphic.canvasRenderer.GetMesh();
        r.Log("Route overlay vertices=" + mesh.vertexCount + " Tiles requested=" + view.ActiveRequestCount +
            " Overview=" + view.IsOverview + " North-up=" + view.UsingNorthUp + " Zoom=" + view.ZoomLevel);
        if (mesh.vertexCount == 0 || view.ActiveRequestCount != 0 || !view.IsOverview || !view.UsingNorthUp)
            throw new System.InvalidOperationException("Route-only preview did not render correctly.");
        foreach (var label in nav.navigationPanel.GetComponentsInChildren<TextMeshProUGUI>())
        {
            label.ForceMeshUpdate();
            if (label.isTextOverflowing) r.LogWarning("Text overflow: " + label.gameObject.name);
        }
        var objects = map.GetComponentsInChildren<Transform>(true);
        var layers = new int[objects.Length];
        GameObject cameraObject = null;
        RenderTexture target = null;
        Texture2D pixels = null;
        try
        {
            for (int i = 0; i < objects.Length; i++) { layers[i] = objects[i].gameObject.layer; objects[i].gameObject.layer = 30; }
            cameraObject = new GameObject("Temporary Map inspection camera", typeof(Camera));
            var camera = cameraObject.GetComponent<Camera>(); camera.enabled = false;
            camera.transform.rotation = map.transform.rotation;
            camera.transform.position = map.transform.position - map.transform.forward;
            camera.orthographic = true; camera.orthographicSize = 355f * map.transform.lossyScale.y;
            camera.nearClipPlane = .01f; camera.farClipPlane = 2f; camera.cullingMask = 1 << 30;
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.035f, .045f, .065f);
            target = new RenderTexture(1000, 900, 24); camera.targetTexture = target; camera.Render();
            var previous = RenderTexture.active;
            try
            {
                RenderTexture.active = target; pixels = new Texture2D(1000, 900, TextureFormat.RGB24, false);
                pixels.ReadPixels(new Rect(0, 0, 1000, 900), 0, 0); pixels.Apply();
            }
            finally { RenderTexture.active = previous; }
            string output = Path.Combine(Path.GetTempPath(), "codex-walking-map-preview.png");
            File.WriteAllBytes(output, pixels.EncodeToPNG()); r.Log(output);
        }
        finally
        {
            for (int i = 0; i < objects.Length; i++) if (objects[i] != null) objects[i].gameObject.layer = layers[i];
            if (cameraObject != null) Object.DestroyImmediate(cameraObject);
            if (pixels != null) Object.DestroyImmediate(pixels);
            if (target != null) { target.Release(); Object.DestroyImmediate(target); }
        }
    }
}
