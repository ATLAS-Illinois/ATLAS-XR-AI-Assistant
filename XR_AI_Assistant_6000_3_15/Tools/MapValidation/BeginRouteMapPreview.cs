using UnityEngine;
using UnityEngine.SceneManagement;
using System.IO;

// Play Mode only. Public Berlin fixture, no tile requests, no saved scene changes.
// Run after opening the main Map page through QuestDisplayUI. Stop Play Mode to restore it.
internal class CommandScript : IRunCommand
{
    public void Execute(ExecutionResult r)
    {
        if (!Application.isPlaying) throw new System.InvalidOperationException("Play Mode required.");
        var map = Object.FindFirstObjectByType<MapSearch>();
        if (map == null) throw new System.InvalidOperationException("Open the main Map page first.");
        var nav = map.walkingNavigation;
        nav.provider.enabled = false;
        nav.mapView.tileUrlTemplate = "";
        string path = Path.Combine(Application.dataPath, "../Tools/MapValidation/Fixtures/BerlinTrailSplitsWalkingRoute.json");
        if (!WalkingRouteProvider.TryParseRoute(File.ReadAllText(path), out WalkingRoute route, out string error))
            throw new System.InvalidOperationException(error);
        GeoCoordinate destination = route.Geometry[route.Geometry.Count - 1];
        nav.PreviewDestination((float)destination.Latitude, (float)destination.Longitude, "Berlin · public route fixture");
        nav.enabled = false;
        nav.mapView.SetRoute(route);
        nav.mapView.SetPosition(route.Geometry[0], true, 75f, true);
        nav.mapView.SetOverview(true);
        nav.titleText.text = "Berlin · public route fixture";
        nav.instructionText.text = "Walking route preview";
        nav.detailText.text = (route.DistanceMeters / 1000).ToString("0.00") + " km · about " + System.Math.Ceiling(route.DurationSeconds / 60) + " min";
        nav.statusText.text = "Offline layout check · street tiles disabled";
        nav.startButton.interactable = true;
        nav.recalculateButton.interactable = true;
        r.Log("Prepared actual Map panel with parsed public route. Await one frame before inspection. No external requests.");
    }
}
