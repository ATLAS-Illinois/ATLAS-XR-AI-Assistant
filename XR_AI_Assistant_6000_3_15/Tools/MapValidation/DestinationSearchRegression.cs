// Unity_RunCommand, Edit or Play Mode. Pure parsing tests; no network, scene, or sensor mutations.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

internal class CommandScript : IRunCommand
{
    private readonly List<string> failures = new List<string>();
    private int checks;
    private static readonly GeoCoordinate Origin = new GeoCoordinate(40.109, -88.227);

    public void Execute(ExecutionResult result)
    {
        try
        {
            string json = File.ReadAllText("Tools/MapValidation/Fixtures/IlliniUnionPhoton.json");
            Check(DestinationSearchData.TrySelectPlace(json, "Illini Union", Origin, true, out DestinationPlace place, out string error), "public campus fixture accepted");
            Check(place != null && place.OsmReference == "W137475374", "building selected instead of first-ranked bus platform");
            Check(place != null && Math.Abs(place.Coordinate.Latitude - 40.1093924) < 1e-8 &&
                Math.Abs(place.Coordinate.Longitude + 88.2272207) < 1e-8, "provider coordinate longitude/latitude order preserved");
            Check(place != null && place.Address.Contains("1401 West Green Street") && place.Address.Contains("Urbana"), "confirmation includes street and city");
            Check(DestinationSearchData.TrySelectPlace(json, "Take me to Illini Union", Origin, true, out place, out error), "simple spoken navigation prefix removed");
            Check(DestinationSearchData.TrySelectPlace(json, "Illini Union Urbana", Origin, true, out place, out error), "name and city query accepted");
            Check(DestinationSearchData.TrySelectPlace(json, "Illini Union Bookstore", Origin, true, out place, out error) && place.OsmReference == "W138183450", "exact bookstore query remains distinct from building");
            Reject(json, "Illini Union Chicago", Origin, true, "wrong city is not silently ignored");
            Reject(json, "Unknown Site", Origin, true, "unrelated top provider result rejected");
            Reject(json, "Illini Union", Origin, false, "no fresh phone fix rejected");
            Reject(json, "Illini Union", new GeoCoordinate(double.NaN, 0), true, "invalid origin rejected");
            Reject(json, "Illini Union", new GeoCoordinate(52, 13), true, "unrelated remote result rejected");
            Reject(json, "Illini Union bus stop", Origin, true, "multiple matching transit points require refinement");

            // Raw JSON fixtures keep this harness compatible with Unity_RunCommand,
            // whose dynamic compiler does not reference Newtonsoft. The project's
            // actual DestinationSearchData parser is still exercised directly.
            string building = Building();
            string one = Envelope(building);
            Check(DestinationSearchData.TrySelectPlace(one, "Illini Union", Origin, true, out place, out error), "single factual match accepted");
            Reject(one, "the", Origin, true, "function word alone cannot select unrelated result");
            Reject(one, "???", Origin, true, "punctuation query cannot select unrelated result");
            string competitor = Building("-88.22", "40.11", "99999", "East Main Street");
            Reject(Envelope(building, competitor), "Illini Union", Origin, true, "same-name buildings are ambiguous instead of nearest-wins");
            Check(!DestinationSearchData.TrySelectPlace(Envelope(building, competitor), "Illini Union", Origin, true, out place, out error) &&
                error.Contains("Several matches"), "ambiguity gives a refinement prompt");
            Check(DestinationSearchData.TrySelectPlace(Envelope(building, competitor), "Illini Union West Green Street", Origin, true,
                out place, out error) && place.OsmReference == "W137475374", "street disambiguates equal names");
            Check(DestinationSearchData.TrySelectPlace(Envelope(building, building), "Illini Union", Origin, true,
                out place, out error), "same OSM object deduplicated");
            foreach (string malformed in new[] { null, "", "[]", "not-json", "{}", "{\"error\":\"busy\"}",
                "{\"type\":\"FeatureCollection\",\"features\":[]}", one + "{}", one.Replace("FeatureCollection", "Feature"),
                one.Replace("\"features\":", "\"features\": [], \"features\":"), new string('x', DestinationSearchData.MaximumResponseBytes + 1) })
                Reject(malformed, "Illini Union", Origin, true, "malformed or error envelope rejected");
            foreach (string bad in new[] { "181", "\"NaN\"", "\"Infinity\"", "\"-88.2\"", "true", "null" })
            {
                Reject(Envelope(Building(bad)), "Illini Union", Origin, true, "invalid longitude rejected");
            }
            Reject(Envelope(Building("-88.2272207", "91")), "Illini Union", Origin, true, "invalid latitude rejected");
            Reject(Envelope(building.Replace("Illini Union", "Illini\\nUnion")), "Illini Union", Origin, true, "control characters in place name rejected");
            Reject(Envelope(Building("-88.2272207", "40.1093924", "-1")), "Illini Union", Origin, true, "missing valid OSM identity rejected");
            Reject("{\"candidates\":[{\"content\":{\"parts\":[{\"text\":\"{\\\"name\\\":\\\"Illini Union\\\",\\\"lat\\\":40.1,\\\"lon\\\":-88.2}\"}]}}]}",
                "Illini Union", Origin, true, "Gemini-generated coordinate envelope rejected");

            string endpoint = "https://photon.komoot.io/api/";
            Check(DestinationSearchData.TryBuildRequest(endpoint, "Union & Library", Origin, true, out string url, out error) &&
                url.Contains("q=Union%20%26%20Library") && url.Contains("lat=40.109&lon=-88.227"), "query escaped and location context included");
            Check(!DestinationSearchData.TryBuildRequest(endpoint, "Union", Origin, false, out url, out error), "request guard rejects stale GPS");
            Check(!DestinationSearchData.TryBuildRequest(endpoint, "Union", new GeoCoordinate(91, 0), true, out url, out error), "request guard rejects invalid origin");
            Check(!DestinationSearchData.TryBuildRequest(endpoint, "\nUnion", Origin, true, out url, out error), "request rejects control characters");
            Check(!DestinationSearchData.TryBuildRequest(endpoint, new string('x', 201), Origin, true, out url, out error), "request bounds input length");
            Check(!DestinationSearchData.TryBuildRequest(endpoint, "take me to ", Origin, true, out url, out error), "empty navigation command rejected");
            foreach (string badEndpoint in new[] { "http://photon.komoot.io/api/", "https://user:secret@example.com/api", "https://example.com/api?key=x", "https://example.com/api#fragment", "not a URL" })
                Check(!DestinationSearchData.TryBuildRequest(badEndpoint, "Union", Origin, true, out url, out error), "unsafe endpoint rejected");
            CultureInfo originalCulture = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
                Check(DestinationSearchData.TryBuildRequest(endpoint, "Union", Origin, true, out url, out error) && url.Contains("lat=40.109&lon=-88.227"), "request coordinates use invariant decimal format");
            }
            finally { CultureInfo.CurrentCulture = originalCulture; }
        }
        catch (Exception exception) { failures.Add("Harness: " + exception); }
        foreach (string failure in failures) result.LogError("Destination search regression: " + failure);
        result.Log("Destination search regression: " + (checks - failures.Count) + "/" + checks + " checks passed; " + failures.Count + " failures.");
    }

    private static string Envelope(params string[] features)
        => "{\"type\":\"FeatureCollection\",\"features\":[" + string.Join(",", features) + "]}";
    private static string Building(string longitude = "-88.2272207", string latitude = "40.1093924",
        string osmId = "137475374", string street = "West Green Street")
        => "{\"type\":\"Feature\",\"geometry\":{\"type\":\"Point\",\"coordinates\":[" + longitude + "," + latitude +
           "]},\"properties\":{\"name\":\"Illini Union\",\"osm_type\":\"W\",\"osm_id\":" + osmId +
           ",\"osm_key\":\"building\",\"osm_value\":\"public\",\"housenumber\":\"1401\",\"street\":\"" + street +
           "\",\"city\":\"Urbana\",\"state\":\"Illinois\",\"country\":\"United States\"}}";
    private void Reject(string json, string query, GeoCoordinate origin, bool fresh, string label)
        => Check(!DestinationSearchData.TrySelectPlace(json, query, origin, fresh, out DestinationPlace place, out string error) && place == null && !string.IsNullOrEmpty(error), label);
    private void Check(bool passed, string label) { checks++; if (!passed) failures.Add(label); }
}
