# Destination search repair — 2026-10-12

Publication note (2026-12-06): dated validation results below are historical records from the local project. `Reports/` paths refer to a private local archive that is not included in this repository. They are not fresh test results for this checkout. See the [project README](../../README.md) for the published setup.

The previous MapSearch sent the place name to Gemini and accepted model-produced coordinates after JSON/range checks. The live phone position was not part of its place lookup. Those checks did not establish that an in-range coordinate belonged to the intended building.

MapSearch now requests a Photon/OpenStreetMap place record after explicit **Find destination**. It provides an approximate current phone position for relevance, requires fresh usable GPS, and independently rejects results beyond 50 km. Name/address matching and OSM identity validation replace generated coordinates. A building with the exact requested name outranks its same-name transit platform when transit was not requested; equal plausible places require city/street refinement. The existing **Use destination** review shows the address and attribution and remains required before requesting a walking route. No scene hierarchy, gesture model, package or credential changes were made.

## Provider and boundaries

- [Photon official API](https://github.com/komoot/photon/blob/master/docs/api-v1.md): forward search, location bias and GeoJSON place facts.
- [Photon public demo conditions](https://github.com/komoot/photon#demo-server): reasonable project use is allowed; extensive use can be throttled and availability is not guaranteed. Production/multi-user deployment should assess a supported provider or self-hosted instance.
- The endpoint is serialized/configurable. Requests are manual, single-flight, separated by two seconds, canceled on edits/page exit, limited to 20 seconds and 256 KiB, and cached in memory for ten minutes (at most 32 responses). Queries and approximate origin reach Photon. No background or per-keystroke geocoding occurs.
- Confirmation retains OpenStreetMap/Photon attribution. Coordinates identify mapped place points, which may be building centres rather than entrances. Destination correctness and entrance accessibility still require user review and physical walking validation.

## Evidence and checks

One HTTPS request from Windows using public campus coordinates (40.109, -88.227) returned `Fixtures/IlliniUnionPhoton.json`. This was not the user's tracked position. The first two same-name results were a bus platform and stop. The third was the building: OSM W137475374, 1401 West Green Street, Urbana, coordinate 40.1093924, -88.2272207. The fixture records provider output, not an independent building survey.

`DestinationSearchRegression.cs` passed **53/53** offline checks using .NET 10 and the project's Newtonsoft.Json assembly. Coverage includes actual multi-result provider shape; exact building versus transit/bookstore; ambiguous equal names; street/city refinement; stale/invalid/remote origins; unrelated/model-generated results; malformed/oversized/duplicate JSON; invalid coordinates/identity; query escaping; HTTPS endpoint validation; and culture-independent coordinates.

Run the same command source using Unity MCP `Unity_RunCommand` from the project working directory, in Edit or Play Mode. The harness constructs raw JSON fixture strings so the tool's dynamic compiler needs no direct Newtonsoft assembly reference; parsing still calls the compiled project implementation. It performs no scene, network or sensor changes. `MapRecoveryRegression.cs` now checks the provider contract rather than the retired Gemini format while retaining its room/recovery lifecycle fixture.

Follow-up integration completed: the same 53/53 checks passed inside Unity, and a separate public-campus-coordinate Unity HTTPS request returned HTTP 200 and selected W137475374. Existing instruction font/bounds fit the Illini Union confirmation in an active isolated text fixture without overflow. These checks do not establish physical headset readability, current GPS quality or correct walking-route endpoint access. A rebuilt Quest test remains required. See `Reports/2026-10-12-fixes/VALIDATION.md` for the complete record.
