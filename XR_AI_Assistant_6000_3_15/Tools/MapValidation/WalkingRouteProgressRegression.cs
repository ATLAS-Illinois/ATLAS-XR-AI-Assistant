// Execute the complete file through Unity MCP Unity_RunCommand after compilation.
// Pure route geometry/progress checks; no scene, device, network, credentials, or reflection.
using System;
using System.Collections.Generic;

internal class CommandScript : IRunCommand
{
    private int assertions;
    private readonly List<string> failures = new List<string>();

    public void Execute(ExecutionResult result)
    {
        CheckRouteValidation();
        CheckProgressAndManeuvers();
        CheckOffRouteAndRecovery();
        CheckArrivalAndAccuracy();
        CheckLoopContinuity();
        CheckAntimeridian();
        foreach (string failure in failures) result.LogError(failure);
        result.Log("Walking route progress: " + (assertions - failures.Count) + "/" + assertions + " checks passed.");
    }

    private void CheckRouteValidation()
    {
        var progress = new WalkingRouteProgress();
        progress.Reset(null);
        Check(!progress.HasRoute && progress.State == WalkingRouteProgressState.NoRoute, "Null route clears state");
        progress.Reset(new WalkingRoute());
        Check(!progress.HasRoute, "Empty route rejected");
        var invalid = Straight(100);
        invalid.Geometry.Add(new GeoCoordinate(double.NaN, 0));
        progress.Reset(invalid);
        Check(!progress.HasRoute, "Nonfinite geometry rejected");
        invalid.Geometry[2] = new GeoCoordinate(91, 0);
        progress.Reset(invalid);
        Check(!progress.HasRoute, "Out-of-range geometry rejected");
        progress.Reset(Straight(0));
        Check(!progress.HasRoute, "Degenerate route rejected");
        var source = Straight(100);
        source.Maneuvers.Add(new RouteManeuver { GeometryIndex = -1, Instruction = "Invalid" });
        source.Maneuvers.Add(new RouteManeuver { GeometryIndex = 1, Instruction = "Provider arrival", Modifier = "arrive" });
        progress.Reset(source);
        source.Geometry.Clear();
        source.Maneuvers[1].Instruction = "Mutated";
        Check(progress.HasRoute, "Route geometry copied defensively");
        Check(progress.NextManeuver.Instruction == "Provider arrival", "Provider instructions copied without invention");
        Check(progress.State == WalkingRouteProgressState.WaitingForLocation, "Valid route waits for GPS");
        Near(progress.TotalDistanceMeters, 100, 0.1, "Geometry distance computed in metres");
    }

    private void CheckProgressAndManeuvers()
    {
        var route = Straight(100);
        route.Geometry.Insert(1, At(0, 40));
        route.DurationSeconds = 80;
        route.Maneuvers.Add(new RouteManeuver { GeometryIndex = 1, Instruction = "Turn left", Modifier = "left", StreetName = "Test path" });
        route.Maneuvers.Add(new RouteManeuver { GeometryIndex = 2, Instruction = "Arrive", Modifier = "arrive" });
        var progress = new WalkingRouteProgress();
        progress.Reset(route);
        Fix(progress, 4, 10, 5, 0);
        Near(progress.ProgressMeters, 10, 0.1, "Initial fix projects to segment");
        Near(progress.ProjectedPosition.Longitude, 0, 0.000001, "Projected point lies on route");
        Near(progress.DistanceRemainingMeters, 90, 0.1, "Remaining path length");
        Near(progress.DurationRemainingSeconds, 72, 0.1, "Remaining duration proportional to path");
        Near(progress.DistanceToNextManeuverMeters, 30, 0.1, "Distance to provider maneuver");
        Check(progress.NextManeuver.Instruction == "Turn left", "Correct upcoming provider maneuver");
        Fix(progress, 0, 25, 5, 1);
        Fix(progress, 0, 43, 5, 2);
        Check(progress.NextManeuver.Instruction == "Arrive", "Passed maneuver advances");
        Fix(progress, 0, 35, 5, 3);
        Near(progress.ProgressMeters, 43, 0.1, "GPS jitter does not rewind route progress");
        Fix(progress, 0, 80, 5, 3);
        Near(progress.ProgressMeters, 43, 0.1, "Duplicate sample time ignored");
        Fix(progress, 0, 80, 5, 2);
        Near(progress.ProgressMeters, 43, 0.1, "Older sample time ignored");
        progress.Reset(null);
        Check(!progress.HasArrived && !progress.IsOffRoute && progress.NextManeuver == null, "Reset clears maneuver and terminal state");
        Near(progress.ProgressMeters, 0, 0, "Reset clears progress");
    }

    private void CheckOffRouteAndRecovery()
    {
        var progress = new WalkingRouteProgress();
        progress.Reset(Straight(300));
        Fix(progress, 0, 10, 5, 0);
        Fix(progress, 80, 10, 5, 1);
        Check(!progress.IsOffRoute, "Single GPS spike does not trigger off-route");
        Fix(progress, 80, 10, 5, 2);
        Check(!progress.IsOffRoute, "Two GPS spikes do not trigger off-route");
        Fix(progress, 80, 10, 5, 2.1);
        Fix(progress, 80, 10, 5, 2.2);
        Check(!progress.IsOffRoute, "Rapid callbacks cannot satisfy hysteresis");
        Fix(progress, 80, 10, 5, 4);
        Check(progress.IsOffRoute && progress.State == WalkingRouteProgressState.OffRoute, "Persistent deviation triggers off-route");
        Near(progress.ProgressMeters, 10, 0.1, "Off-route fixes do not advance guidance");
        Fix(progress, 0, 15, 5, 5);
        Check(progress.IsOffRoute, "One recovery fix is insufficient");
        Fix(progress, 0, 16, 5, 6);
        Check(!progress.IsOffRoute && progress.State == WalkingRouteProgressState.Navigating, "Repeated on-route fixes recover");
        Near(progress.ProgressMeters, 16, 0.1, "Recovery resumes progress");
        Fix(progress, 80, 16, 5, 7);
        Fix(progress, 0, 17, 5, 8);
        Fix(progress, 80, 17, 5, 9);
        Check(!progress.IsOffRoute, "Intermittent deviation resets off-route timer");
    }

    private void CheckArrivalAndAccuracy()
    {
        var progress = new WalkingRouteProgress();
        progress.Reset(Straight(100));
        Fix(progress, 0, 85, 5, 0);
        Check(!progress.HasArrived, "Single close fix does not announce arrival");
        Fix(progress, 0, 90, 5, 1);
        Check(!progress.HasArrived, "Arrival requires sustained close fixes");
        Fix(progress, 0, 92, 80, 2);
        Check(!progress.HasArrived && !progress.IsLocationReliable && progress.State == WalkingRouteProgressState.PoorAccuracy,
            "Poor GPS pauses arrival and guidance");
        Near(progress.ProgressMeters, 90, 0.1, "Poor GPS does not advance progress");
        Fix(progress, 0, 92, 5, 3);
        Fix(progress, 0, 93, 5, 4);
        Check(!progress.HasArrived, "Poor GPS resets arrival vote sequence");
        Fix(progress, 0, 94, 5, 6);
        Check(progress.HasArrived && progress.State == WalkingRouteProgressState.Arrived, "Three close fixes over three seconds confirm arrival");
        Fix(progress, 40, 50, 5, 7);
        Check(progress.HasArrived, "Arrival stays latched until reset");
        progress.Reset(Straight(100));
        Fix(progress, 0, 90, 40, 0);
        Fix(progress, 0, 92, 40, 2);
        Fix(progress, 0, 94, 40, 4);
        Check(!progress.HasArrived, "Moderate accuracy cannot announce arrival");
        progress.Reset(Straight(100));
        Fix(progress, 0, 82, double.NaN, 0);
        Fix(progress, 0, 82, double.NaN, 2);
        Fix(progress, 0, 82, double.NaN, 4);
        Check(progress.IsLocationReliable && !progress.HasArrived, "Legacy unknown accuracy uses tighter arrival radius");
        Fix(progress, 0, 95, double.NaN, 5);
        Fix(progress, 0, 95, double.NaN, 6);
        Fix(progress, 0, 95, double.NaN, 8);
        Check(progress.HasArrived, "Legacy unknown accuracy supports sustained close arrival");
        progress.Reset(Straight(100));
        progress.Update(double.NaN, 0, 5, 0);
        Check(!progress.IsLocationReliable, "Invalid latitude rejected");
        Fix(progress, 0, 10, -1, 1);
        Check(!progress.IsLocationReliable, "Negative accuracy rejected");
        Fix(progress, 0, 10, double.PositiveInfinity, 2);
        Check(!progress.IsLocationReliable, "Infinite accuracy rejected");
    }

    private void CheckLoopContinuity()
    {
        var route = new WalkingRoute
        {
            Geometry = new List<GeoCoordinate> { At(0, 0), At(0, 200), At(5, 200), At(5, 0) }
        };
        var progress = new WalkingRouteProgress();
        progress.Reset(route);
        Fix(progress, 0, 5, 5, 0);
        Fix(progress, 5, 8, 5, 1);
        Check(progress.ProgressMeters < 35, "Nearby return leg does not jump across a hairpin");
        Fix(progress, 0, 180, 5, 2);
        Check(progress.ProgressMeters < 35, "Implausible forward teleport does not advance guidance");
        route.Geometry.Add(At(0, 0));
        progress.Reset(route);
        Fix(progress, 0, 0, 5, 0);
        Fix(progress, 0, 0, 5, 2);
        Fix(progress, 0, 0, 5, 4);
        Check(!progress.HasArrived, "Loop start beside destination cannot announce arrival");
    }

    private void CheckAntimeridian()
    {
        var route = new WalkingRoute
        {
            Geometry = new List<GeoCoordinate> { new GeoCoordinate(0, 179.999), new GeoCoordinate(0, -179.999) }
        };
        var progress = new WalkingRouteProgress();
        progress.Reset(route);
        Check(progress.TotalDistanceMeters > 220 && progress.TotalDistanceMeters < 224, "Antimeridian uses short geographic distance");
        progress.Update(0, 180, 5, 0);
        Near(progress.ProgressMeters, progress.TotalDistanceMeters / 2, 0.1, "Antimeridian projection does not wrap around globe");
    }

    private static WalkingRoute Straight(double metres) => new WalkingRoute
    {
        Geometry = new List<GeoCoordinate> { At(0, 0), At(0, metres) }, DurationSeconds = metres
    };

    private static GeoCoordinate At(double east, double north) => new GeoCoordinate(north / 111194.92664455874, east / 111194.92664455874);

    private static void Fix(WalkingRouteProgress progress, double east, double north, double accuracy, double time)
    {
        GeoCoordinate point = At(east, north);
        progress.Update(point.Latitude, point.Longitude, accuracy, time);
    }

    private void Near(double actual, double expected, double tolerance, string message) => Check(Math.Abs(actual - expected) <= tolerance, message);

    private void Check(bool condition, string message)
    {
        assertions++;
        if (!condition) failures.Add(message);
    }
}
