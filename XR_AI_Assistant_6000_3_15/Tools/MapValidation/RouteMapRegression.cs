// Execute through Unity MCP Unity_RunCommand. Pure public geometry checks only.
// Creates no objects, reads no cache and sends no tile/provider/network requests.
using System;
using System.Collections.Generic;
using UnityEngine;

internal class CommandScript : IRunCommand
{
    private int assertions;
    private readonly List<string> failures = new List<string>();

    public void Execute(ExecutionResult result)
    {
        RouteMapView.WebMercator(new GeoCoordinate(0, 0), out double x, out double y);
        Near(x, 0.5, 0.000000001, "Greenwich is world centre X");
        Near(y, 0.5, 0.000000001, "Equator is world centre Y");
        RouteMapView.WebMercator(new GeoCoordinate(90, 180), out x, out y);
        Near(x, 1, 0.000000001, "East antimeridian boundary");
        Check(y >= 0 && y < 0.000001, "North pole clamps to finite Mercator top");
        RouteMapView.WebMercator(new GeoCoordinate(-90, -180), out x, out y);
        Near(x, 0, 0.000000001, "West antimeridian boundary");
        Check(y <= 1 && y > 0.999999, "South pole clamps to finite Mercator bottom");

        Check(RouteMapView.IsValid(new GeoCoordinate(0, 0)), "Zero location valid");
        Check(RouteMapView.IsValid(new GeoCoordinate(-90, -180)), "Coordinate boundaries valid");
        Check(!RouteMapView.IsValid(new GeoCoordinate(double.NaN, 0)), "NaN latitude rejected");
        Check(!RouteMapView.IsValid(new GeoCoordinate(0, double.PositiveInfinity)), "Infinite longitude rejected");
        Check(!RouteMapView.IsValid(new GeoCoordinate(90.1, 0)), "Invalid latitude rejected");
        Check(!RouteMapView.IsValid(new GeoCoordinate(0, -180.1)), "Invalid longitude rejected");
        Near(RouteMapView.WrappedDelta(0.998), -0.002, 0.000000001, "Westward short wrap");
        Near(RouteMapView.WrappedDelta(-0.998), 0.002, 0.000000001, "Eastward short wrap");
        Near(RouteMapView.WrappedDelta(2.1), 0.1, 0.000000001, "Repeated world wrap");

        Vector2 origin = RouteMapView.Project(new GeoCoordinate(0, 0), 0.5, 0.5, 17, 0);
        Check(origin.sqrMagnitude < 0.00001f, "Map centre projects to zero");
        Vector2 east = RouteMapView.Project(new GeoCoordinate(0, 0.001), 0.5, 0.5, 17, 0);
        Check(east.x > 0 && Math.Abs(east.y) < 0.00001, "North-up east points right");
        Vector2 north = RouteMapView.Project(new GeoCoordinate(0.001, 0), 0.5, 0.5, 17, 0);
        Check(north.y > 0 && Math.Abs(north.x) < 0.00001, "North-up north points up");
        Vector2 eastUp = RouteMapView.Project(new GeoCoordinate(0, 0.001), 0.5, 0.5, 17, 90);
        Check(eastUp.y > 0 && Math.Abs(eastUp.x) < 0.00001, "Facing east puts east above position");
        Vector2 northLeft = RouteMapView.Project(new GeoCoordinate(0.001, 0), 0.5, 0.5, 17, 90);
        Check(northLeft.x < 0 && Math.Abs(northLeft.y) < 0.00001, "Facing east puts north left");
        Vector2 southUp = RouteMapView.Project(new GeoCoordinate(-0.001, 0), 0.5, 0.5, 17, 180);
        Check(southUp.y > 0 && Math.Abs(southUp.x) < 0.00001, "Facing south puts south above position");
        Vector2 closer = RouteMapView.Project(new GeoCoordinate(0, 0.001), 0.5, 0.5, 18, 0);
        Near(closer.x, east.x * 2, 0.001, "Zoom in doubles screen displacement");
        RouteMapView.WebMercator(new GeoCoordinate(0, 179.999), out x, out y);
        Vector2 crossed = RouteMapView.Project(new GeoCoordinate(0, -179.999), x, y, 17, 0);
        Check(crossed.x > 0 && crossed.x < 200 && Math.Abs(crossed.y) < 0.001, "Date-line route takes short eastward displacement");

        Check(RouteMapView.IsTileTemplateValid("https://tile.openstreetmap.org/{z}/{x}/{y}.png"), "HTTPS XYZ provider accepted");
        Check(!RouteMapView.IsTileTemplateValid(""), "Blank provider disables tile fetch");
        Check(!RouteMapView.IsTileTemplateValid(null), "Null provider disables tile fetch");
        Check(!RouteMapView.IsTileTemplateValid("http://tile.openstreetmap.org/{z}/{x}/{y}.png"), "Insecure provider rejected");
        Check(!RouteMapView.IsTileTemplateValid("https://example.com/{z}/{x}.png"), "Incomplete template rejected");
        Check(!RouteMapView.IsTileTemplateValid("https://user:password@example.com/{z}/{x}/{y}.png"), "Embedded URL credentials rejected");

        Rect clip = new Rect(-10, -10, 20, 20);
        Vector2 a = new Vector2(-20, 0), b = new Vector2(20, 0);
        Check(RouteMapGraphic.ClipSegment(ref a, ref b, clip), "Crossing horizontal segment visible");
        Near(a.x, -10, 0.00001, "Left edge clipped"); Near(b.x, 10, 0.00001, "Right edge clipped");
        a = new Vector2(0, -20); b = new Vector2(0, 20);
        Check(RouteMapGraphic.ClipSegment(ref a, ref b, clip), "Crossing vertical segment visible");
        Near(a.y, -10, 0.00001, "Bottom edge clipped"); Near(b.y, 10, 0.00001, "Top edge clipped");
        a = new Vector2(-20, -20); b = new Vector2(20, 20);
        Check(RouteMapGraphic.ClipSegment(ref a, ref b, clip), "Crossing diagonal visible");
        Near(a.x, -10, 0.00001, "Diagonal entry clipped"); Near(b.y, 10, 0.00001, "Diagonal exit clipped");
        a = new Vector2(-20, 11); b = new Vector2(20, 11);
        Check(!RouteMapGraphic.ClipSegment(ref a, ref b, clip), "Parallel outside segment rejected");
        a = new Vector2(11, -20); b = new Vector2(11, 20);
        Check(!RouteMapGraphic.ClipSegment(ref a, ref b, clip), "Vertical outside segment rejected");
        a = new Vector2(-3, 2); b = new Vector2(4, 8);
        Check(RouteMapGraphic.ClipSegment(ref a, ref b, clip), "Inside segment retained");
        Near(a.x, -3, 0.00001, "Inside start unchanged"); Near(b.y, 8, 0.00001, "Inside end unchanged");
        a = Vector2.zero; b = Vector2.zero;
        Check(RouteMapGraphic.ClipSegment(ref a, ref b, clip), "Degenerate inside segment handled");

        foreach (string failure in failures) result.LogError(failure);
        result.Log("Map projection and clipping: " + (assertions - failures.Count) + "/" + assertions + " checks passed. No network or scene operations.");
    }

    private void Near(double actual, double expected, double tolerance, string name)
    {
        Check(!double.IsNaN(actual) && Math.Abs(actual - expected) <= tolerance, name);
    }
    private void Check(bool condition, string name) { assertions++; if (!condition) failures.Add(name); }
}
