// Execute via Unity MCP Unity_RunCommand. Public parser API only; no network requests or scene mutation.
using System;
using System.Collections.Generic;

internal class CommandScript : IRunCommand
{
    private readonly List<string> failures = new List<string>();
    private int assertions;

    public void Execute(ExecutionResult result)
    {
        try
        {
            Check(WalkingRouteProvider.TryParseRoute(Sample(), out WalkingRoute route, out string error), "valid pedestrian route accepted");
            Check(error == null && route != null, "success exposes route without error");
            if (route != null)
            {
                Check(route.Geometry.Count == 3, "complete route overview preserved");
                Check(route.Geometry[0].Latitude == 40 && route.Geometry[0].Longitude == -88, "GeoJSON longitude latitude order converted");
                Check(route.DistanceMeters == 240.5 && route.DurationSeconds == 192.4, "provider distance and duration preserved");
                Check(route.Maneuvers.Count == 3, "all pedestrian maneuvers retained");
                Check(route.Maneuvers[1].GeometryIndex == 1, "turn mapped to ordered route geometry");
                Check(route.Maneuvers[0].Instruction == "Head north on Campus Walk", "departure follows provider bearing");
                Check(route.Maneuvers[1].Instruction == "Turn right onto Library Walk", "turn uses provider modifier and street");
                Check(route.Maneuvers[2].Instruction == "Arrive at your destination", "arrival instruction retained");
                Check(route.Attribution.Contains("OpenStreetMap") && route.Attribution.Contains("TrailSplits"), "provider attribution retained");
                Check(WalkingRouteProvider.MatchesRequestedEndpoints(route, new GeoCoordinate(40, -88), new GeoCoordinate(40.001, -87.999)), "route matches requested endpoints");
                Check(!WalkingRouteProvider.MatchesRequestedEndpoints(route, new GeoCoordinate(41, -88), new GeoCoordinate(40.001, -87.999)), "unrelated start rejected");
                Check(!WalkingRouteProvider.MatchesRequestedEndpoints(route, new GeoCoordinate(40, -88), new GeoCoordinate(41, -87.999)), "unrelated destination rejected");
                Check(!WalkingRouteProvider.MatchesRequestedEndpoints(route, new GeoCoordinate(double.NaN, -88), new GeoCoordinate(40.001, -87.999)), "invalid requested coordinate rejected");
                Check(!WalkingRouteProvider.MatchesRequestedEndpoints(null, new GeoCoordinate(40, -88), new GeoCoordinate(40.001, -87.999)), "missing endpoint geometry rejected");
            }
            Reject(null, "null rejected");
            Reject("", "empty rejected");
            Reject("not-json", "invalid JSON rejected");
            Reject("[]", "wrong envelope shape rejected");
            Reject(Sample() + "{}", "trailing JSON rejected");
            Reject(Sample().Replace("\"code\":\"Ok\"", "\"code\":\"NoRoute\",\"code\":\"Ok\""), "duplicate response properties rejected");
            Reject("{\"code\":\"NoRoute\"}", "NoRoute rejected");
            Reject("{\"code\":\"NoSegment\"}", "NoSegment rejected");
            Reject(Sample().Replace("\"Ok\"", "\"InvalidQuery\""), "non-OK provider status rejected");
            Reject(Sample().Replace("\"walking\"", "\"driving\""), "car response rejected");
            Reject(Sample().Replace("\"walking\"", "\"ferry\""), "nonwalking response rejected");
            Reject(Sample().Replace("\"pedestrian\"", "\"auto\""), "nonpedestrian costing rejected even with walking step labels");
            string trailSplits = Sample().Replace("\"weight_name\":\"pedestrian\"", "\"weight_name\":\"trailsplits\"");
            Check(WalkingRouteProvider.TryParseRoute(trailSplits, out route, out error) && route != null &&
                error == null && route.Maneuvers.Count == 3, "TrailSplits alias accepted when every step is walking");
            const string walkingTurn = "\"mode\":\"walking\",\"maneuver\":{\"type\":\"turn\"";
            Reject(trailSplits.Replace(walkingTurn, "\"mode\":\"driving\",\"maneuver\":{\"type\":\"turn\""),
                "TrailSplits alias cannot admit a driving step among walking steps");
            Reject(trailSplits.Replace(walkingTurn, "\"mode\":\"ferry\",\"maneuver\":{\"type\":\"turn\""),
                "TrailSplits alias cannot admit a ferry step among walking steps");
            Reject(trailSplits.Replace(walkingTurn, "\"maneuver\":{\"type\":\"turn\""),
                "TrailSplits alias requires a mode on every step");
            Reject(trailSplits.Replace(walkingTurn, "\"mode\":null,\"maneuver\":{\"type\":\"turn\""),
                "TrailSplits alias rejects a null step mode");
            const string trailSplitsWeight = "\"weight_name\":\"trailsplits\"";
            Reject(trailSplits.Replace(trailSplitsWeight, "\"weight_name\":42"), "numeric weight name rejected");
            Reject(trailSplits.Replace(trailSplitsWeight, "\"weight_name\":true"), "boolean weight name rejected");
            Reject(trailSplits.Replace(trailSplitsWeight, "\"weight_name\":null"), "null weight name rejected");
            Reject(trailSplits.Replace(trailSplitsWeight, "\"weight_name\":[\"trailsplits\"]"), "array weight name rejected");
            Reject(trailSplits.Replace(trailSplitsWeight, "\"weight_name\":{\"name\":\"trailsplits\"}"), "object weight name rejected");
            Check(WalkingRouteProvider.TryParseRoute(trailSplits.Replace(trailSplitsWeight + ",", ""), out route, out error)
                && route != null && error == null, "missing weight name remains compatible when every step is walking");
            // Fixed independently encoded precision-six sample; latitude precedes longitude in polyline data.
            const string polyline6 = "__lhkA~~azfDo}@??o}@";
            Check(WalkingRouteProvider.TryParseRoute(WithEncodedGeometry(polyline6), out route, out error),
                "precision-six encoded walking route accepted");
            if (route != null)
            {
                Check(route.Geometry.Count == 3, "encoded route preserves all three points");
                Check(Math.Abs(route.Geometry[0].Latitude - 40) < 0.0000001 && Math.Abs(route.Geometry[0].Longitude + 88) < 0.0000001,
                    "encoded first point uses latitude-longitude order and six-digit precision");
                Check(Math.Abs(route.Geometry[1].Latitude - 40.001) < 0.0000001 && Math.Abs(route.Geometry[1].Longitude + 88) < 0.0000001,
                    "encoded latitude delta retains precision");
                Check(Math.Abs(route.Geometry[2].Latitude - 40.001) < 0.0000001 && Math.Abs(route.Geometry[2].Longitude + 87.999) < 0.0000001,
                    "encoded longitude delta retains precision");
            }
            Reject(WithEncodedGeometry(polyline6.Substring(0, polyline6.Length - 1)), "truncated encoded coordinate rejected");
            Reject(WithEncodedGeometry("!" + polyline6), "invalid low ASCII polyline character rejected");
            Reject(WithEncodedGeometry("\u00e9" + polyline6), "invalid non-ASCII polyline character rejected");
            Reject(WithEncodedGeometry("~~~~~~~~~~~~~?" + polyline6), "excessive encoded varint rejected");
            Reject(WithEncodedGeometry("_keqlD?o}@?"), "encoded out-of-range latitude rejected");
            Reject(WithEncodedGeometry("__lhkA~~azfD"), "single-point encoded geometry rejected");
            Reject(WithEncodedGeometry(polyline6 + new string('?', 19996)), "encoded geometry over ten thousand points rejected");
            string liveFixture = System.IO.File.ReadAllText(System.IO.Path.Combine(UnityEngine.Application.dataPath,
                "../Tools/MapValidation/Fixtures/BerlinTrailSplitsPolyline6WalkingRoute.json"));
            Check(WalkingRouteProvider.TryParseRoute(liveFixture, out route, out error) && route != null && error == null,
                "captured public TrailSplits all-walking polyline6 response accepted");
            string providerText = Sample().Replace("\"type\":\"turn\",\"modifier\":\"right\"", "\"type\":\"turn\",\"modifier\":\"right\",\"instruction\":\"Untrusted extra provider text\"");
            Check(WalkingRouteProvider.TryParseRoute(providerText, out route, out error) && route.Maneuvers[1].Instruction == "Turn right onto Library Walk",
                "Valhalla instruction extras do not replace deterministic maneuver facts");
            Reject(Sample().Replace("\"distance\":4.5", "\"distance\":100.1"), "remote network snap rejected");
            Reject(Sample().Replace("\"distance\":4.5", "\"distance\":-1"), "negative network snap rejected");
            Reject(Sample().Replace("\"distance\":4.5", "\"distance\":\"4.5\""), "string snap rejected");
            Reject(Sample().Replace("\"distance\":240.5", "\"distance\":0"), "zero route distance rejected");
            Reject(Sample().Replace("\"duration\":192.4", "\"duration\":-1"), "negative route duration rejected");
            Reject(Sample().Replace("\"distance\":240.5", "\"distance\":NaN"), "nonfinite route distance rejected");
            Reject(Sample().Replace("\"LineString\"", "\"Polygon\""), "non-line geometry rejected");
            Reject(Sample().Replace("[-88,40]", "[-188,40]"), "invalid longitude rejected");
            Reject(Sample().Replace("[-88,40]", "[-88,91]"), "invalid latitude rejected");
            Reject(Sample().Replace("[-88,40]", "[\"-88\",40]"), "string coordinate rejected");
            Reject(Sample().Replace("[-88,40]", "[-88]"), "incomplete coordinate rejected");
            Reject(Sample().Replace("[-88,40]", "[-88,40,0]"), "unexpected dimensionality rejected");
            Reject(Sample().Replace("[-87.999,40.001]", "[-88,40]").Replace("[-88,40.001]", "[-88,40]"), "zero length geometry rejected");
            Reject(Sample().Replace("\"location\":[-88,40.001]", "\"location\":[-87,40.001]"), "turn outside overview rejected");
            Reject(Sample().Replace("\"type\":\"depart\"", "\"type\":\"turn\",\"modifier\":\"left\""), "missing depart rejected");
            Reject(Sample().Replace("\"type\":\"arrive\"", "\"type\":\"turn\",\"modifier\":\"left\""), "missing arrive rejected");
            Reject(Sample().Replace("\"modifier\":\"right\"", "\"modifier\":\"invented\""), "unknown turn modifier rejected");
            CheckInstruction("turn", "uturn", "Turn around onto Library Walk", "U-turn phrased from provider fact");
            CheckInstruction("turn", "sharp left", "Turn sharply left onto Library Walk", "sharp turn phrased");
            CheckInstruction("fork", "slight right", "Keep right at the fork onto Library Walk", "fork phrased");
            CheckInstruction("new name", "straight", "Continue on Library Walk", "road rename is not invented turn");
            CheckInstruction("provider future type", "left", "Turn left onto Library Walk", "unknown maneuver uses specified modifier");
            string roundabout = Sample().Replace("\"type\":\"turn\",\"modifier\":\"right\"", "\"type\":\"roundabout\",\"exit\":3");
            Check(WalkingRouteProvider.TryParseRoute(roundabout, out route, out error) &&
                route.Maneuvers[1].Instruction == "At the roundabout, take exit 3 onto Library Walk", "roundabout uses explicit exit");
            string bounded = Sample().Replace("Library Walk", new string('A', 1000) + "\\n");
            Check(WalkingRouteProvider.TryParseRoute(bounded, out route, out error) && route.Maneuvers[1].StreetName.Length == 100,
                "road name bounded without affecting route");
            Reject(new string(' ', 2097153), "oversized body rejected");
            string many = "[-88,40]";
            for (int i = 0; i < 10000; i++) many += ",[-88,40.001]";
            Reject(Sample().Replace("[-88,40],[-88,40.001],[-87.999,40.001]", many), "geometry limit enforced");
            Check(WalkingRouteProvider.TryParseRoute(Sample().Replace("\"distance\":4.5", "\"distance\":100"), out route, out error), "100 metre snap boundary accepted");
            Reject(Sample().Replace("\"location\":[-88,40.001]", "\"location\":[-87.999,40.001]")
                .Replace("\"location\":[-87.999,40.001]},\"name\":\"\"", "\"location\":[-88,40.001]},\"name\":\"\""), "reverse-order arrival rejected");
        }
        catch (Exception exception)
        {
            failures.Add("Harness exception: " + exception.GetType().Name);
        }
        foreach (string failure in failures) result.LogError("Walking provider regression failed: " + failure);
        result.Log("Walking provider parser: " + (assertions - failures.Count) + "/" + assertions +
            " checks passed. Public parser API; mock coordinates only; no network or scene changes.");
    }

    private void CheckInstruction(string type, string modifier, string expected, string name)
    {
        string json = Sample().Replace("\"type\":\"turn\",\"modifier\":\"right\"", "\"type\":\"" + type + "\",\"modifier\":\"" + modifier + "\"");
        Check(WalkingRouteProvider.TryParseRoute(json, out WalkingRoute route, out string error) && route.Maneuvers[1].Instruction == expected, name);
    }
    private void Reject(string json, string name)
    {
        Check(!WalkingRouteProvider.TryParseRoute(json, out WalkingRoute route, out string error) && route == null && !string.IsNullOrWhiteSpace(error), name);
    }
    private void Check(bool condition, string name) { assertions++; if (!condition) failures.Add(name); }
    private static string WithEncodedGeometry(string encoded) => Sample().Replace(
        "{\"type\":\"LineString\",\"coordinates\":[[-88,40],[-88,40.001],[-87.999,40.001]]}",
        "\"" + encoded.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"");
    private static string Sample() => @"{
        ""code"":""Ok"",""waypoints"":[{""distance"":4.5},{""distance"":3}],
        ""routes"":[{""weight_name"":""pedestrian"",""distance"":240.5,""duration"":192.4,
        ""geometry"":{""type"":""LineString"",""coordinates"":[[-88,40],[-88,40.001],[-87.999,40.001]]},
        ""legs"":[{""steps"":[
            {""mode"":""walking"",""maneuver"":{""type"":""depart"",""bearing_after"":0,""location"":[-88,40]},""name"":""Campus Walk""},
            {""mode"":""walking"",""maneuver"":{""type"":""turn"",""modifier"":""right"",""location"":[-88,40.001]},""name"":""Library Walk""},
            {""mode"":""walking"",""maneuver"":{""type"":""arrive"",""location"":[-87.999,40.001]},""name"":""""}
        ]}]}]}";
}
