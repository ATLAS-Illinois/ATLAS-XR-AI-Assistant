# Map regression checks

Publication note (2026-12-06): dated validation results below are historical records from the local project. `Reports/` paths refer to a private local archive that is not included in this repository. They are not fresh test results for this checkout. See the [project README](../../README.md) for the published setup.

## October 18, 2026: assisted destination wording and confirmation

`DestinationQueryRegression.cs` checks the AI name/address/city schema, malformed or coordinate-bearing output, distinct same-name suggestions, exact provider identity, address/locality conflicts, ECEB postal/provider differences, Alma Mater versus Armory, explicit spoken city constraints, and ambiguous or distant records. Run it through `Unity_RunCommand` after compilation in idle Edit Mode, along with `DestinationSearchRegression.cs`. Both are pure checks with public fixtures and no service requests. The offline .NET harness uses the same production helpers and command sources: **53 existing + 98 new = 151 passed**.

`MapDestinationSearchValidation.Start()` is an Editor-only Play Mode fixture, also exposed at **Tools > Ray-Ban Display > Validate destination matching UI offline**. Start only from the saved, clean main scene with Maps inactive. It injects pending public provider candidates using reflection, exercises the actual focused controls, checks readout/confirmation layout, GPS rejection, alternative cycling, cancellation and reopening, then restores temporary references and stops Play Mode. **27/27 checks passed**. This fixture does not validate live speech, phone location, a network route, or physical gestures. Do not modify scripts during the run; a domain reload interrupts its temporary test state.

Separate limited live probes verified ECEB and Armor through Gemini hints and Photon, using a fixed public campus location. They used the existing Gemini account and normal API billing. Do not repeat live requests as part of regression loops. Current validation and limits (local-only archive: `Reports/2026-10-18-MapDestinationSearch/VALIDATION.md`; not included in this repository) distinguish compilation, pure helper tests, Play Mode UI checks, live .NET service probes, and the still-required Android/outdoor retest.

## October 12, 2026: destination accuracy and phone recovery

The current Map search uses Photon/OpenStreetMap records with name/address confirmation, replacing the earlier Gemini coordinate path. `DestinationSearchRegression.cs` passed 53/53 checks inside Unity; a separate public-coordinate Unity HTTPS request selected the Illini Union building rather than its adjacent transit stops. Phone/bearing passed 48/48, route provider 81/81, route progress 48/48, projection/clipping 44/44, Map recovery 50/50, walking lifecycle 45/45 and the new `PhonePairingPersistenceRegression.cs` 10/10. Total: **379/379 Unity assertions**. Recovery/persistence fixtures require Play Mode and preserve the original saved room preference. The destination suite runs in Edit Mode without direct Newtonsoft tool references.

These checks do not validate real phone accuracy or a headset journey. The prepared phone companion remains unpublished. See complete current validation (local-only archive: `Reports/2026-10-12-fixes/VALIDATION.md`; not included in this repository) for changes, Console state, tool limitations and physical follow-up. The dated sections below preserve earlier results and provider behavior as history.

## September 27, 2026: current TrailSplits response compatibility

- User's Quest 3 standalone recording reached destination preview and displayed "The service did not return a walking-only route." Phone pairing and visible tiles succeeded; this does not validate a physical walking journey.
- The production endpoint now returns `weight_name: trailsplits` and precision-six encoded geometry, matching its current [routing documentation](https://trailsplits.com/api#routing). The old parser rejected the label, and then would reject the encoded geometry. Indoor GPS quality is separate from this reproducible response-format mismatch.
- `WalkingRouteProvider` supports the new label and bounded polyline6 decoding alongside historical GeoJSON. Every step must still be walking; endpoint/snap checks, coordinate bounds, point/body limits and ordered maneuvers remain enforced. Credits now identify TrailSplits.
- The new public fixture `Fixtures/BerlinTrailSplitsPolyline6WalkingRoute.json` was fetched September 27 using public Berlin coordinates 52.517037,13.388860 to 52.529407,13.397634. It contains no user's location or credentials. The response has 224 points, 28 walking maneuvers, 1,949 metres and 1,571 seconds; it is distinct from the older Valhalla fixtures.
- Actual Unity checks after compilation: **81/81 provider checks** (old/new formats, fixed precision-six coordinates, malformed/truncated/oversized geometry and nonwalking/missing step modes); **48/48 progress checks**. A separate request through the production provider in Play Mode accepted the same 224-point/28-maneuver public route, including endpoint matching. The temporary provider was destroyed and Play Mode stopped.
- This validates Editor parsing and live request integration. No rebuilt Android application or new physical phone/headset journey was tested after the repair. Existing sample-obsolescence/account warnings remain separate. The legacy public phone tracker still omits accuracy/original GPS timestamps; it was not changed or published by this repair.

`PhoneAndBearingRegression.cs` is a Unity MCP command, intentionally stored outside `Assets`.

1. Wait for Unity compilation and asset import to finish.
2. Submit the entire file as `Code` to `Unity_RunCommand`; title it `Map phone and bearing public API regression`.
3. Review the completed assertion count and any named failures. The command can run in Edit Mode or Play Mode.

The command uses public APIs only. It creates an isolated preview scene, registers temporary objects, and destroys the fixture and preview scene in `finally`. The phone fixture stays inactive and its component disabled, so room correction, reset, and retry never open a socket or activate credential-loading lifecycle callbacks. It does not access credentials, record audio, or change the live Map scene.

Coverage: ASCII room validation, correction of an entered room, retry/reset while disabled, room entry after reset, initial sensor state, explicit zero-coordinate destinations, invalid destination rejection, replacement/clearing of previous target results, and default north-up orientation.

Limitations: These checks do not inject network packets or sensor values. Parser internals, aged/replayed samples, reconnect timing, automatic page lifecycle behavior, bearing mathematics, frame-driven arrow updates, and a physical phone/headset journey require separate validation. Earlier reflection-based versions of this harness were rejected by Unity MCP before execution; their assertions must not be reported as passed. The current harness contains no reflection or private-member access.

## Map page recovery

Run `MapRecoveryRegression.cs` through the same tool while the saved main scene is in Play Mode. It reuses the existing EventSystem, creates a temporary additive scene, and restores selection and unloads the fixture afterward. The fixture phone stays disabled, and dictation is unassigned; no relay or model requests or microphone recording occur.

This checks room normalization, malformed destination responses, explicit submission, wrong-room correction, reset/retry controls, selection recovery when a control becomes disabled, and enable/disable listener lifecycle. It also checks destination clearing through the public API. It does not force private pending-request states or simulate live GPS.

## Recorded validation: 2026-09-19

- Unity 6000.3.15f1 compiled the changed scripts successfully.
- Phone/bearing public API command: **39/39 passed**.
- Map recovery command in Play Mode: **73/73 passed** using normal component lifecycle. An initial preview-scene fixture did not run lifecycle callbacks; replacing that test fixture resolved its failures without further runtime code changes.
- Actual main Map page: opened through QuestDisplayUI; rejected room `12`; Change room cleared input/room and restored microphone focus; instructions fit their bounds; arrow stayed hidden without fresh location.
- Phone companion simulated network/sensor tests: **9/9 passed** (`Tools/PhoneTracker/tracker.test.cjs`).
- Temporary scenes were removed; only the main scene remained before stopping Play Mode.
- Final Console: three warning entries (Oculus runtime initialization failure, no microphone detected, Unity account-service timeout) and three error entries from MRUK PassthroughCameraAccess (two Android-only camera API errors and an Update NullReferenceException during teardown). No Map runtime exceptions were observed. These Windows Editor checks do not validate physical Quest or phone operation.
- Final Editor state: Play Mode stopped, compilation/import idle, main scene saved and clean, one OVRCameraRig and one EventSystem, all recovery references assigned, microphone initial focus assigned, and Map Page inactive as before.
- Physical phone/Quest pairing, real dictation, relay reconnect timing, remote geocoding, and outdoor location accuracy remain unverified. The companion website has not been published.

## Phone-compass follow-up (2026-09-19)

The user confirmed that the arrow should rotate with the phone. Main-scene `SpatialAirTag.orientation` is now saved as `PhoneHeading`; its reusable component's NorthUp default remains unchanged. MapSearch instructions and connection feedback now describe the selected mode and distinguish stale compass from live GPS. A live diagnostic observed incoming phone headings while the old NorthUp setting ignored them, followed by stale data from the legacy webpage. The phone replacement now publishes turns at up to 10 Hz and requests genuine stationary GPS refreshes.

After these changes: Unity compilation passed, the Map recovery command passed 73/73 in Play Mode, and the phone suite passed 20/20. Tests did not publish the tracker, verify physical compass accuracy, or establish end-to-end live operation of the updated webpage.

Final follow-up Editor state: Play Mode stopped, import/compile idle, saved main scene clean with PhoneHeading selected. Console contained four warning entries and five errors from Link/OpenXR/passthrough/MRUK or the Unity account service; no Map error was reported. These existing environment/SDK issues are separate from the compass correction.

## Stage two: walking route and compact map checks

Stage two retains Gemini destination confirmation and the unchanged hosted phone tracker, then requests a pedestrian route from TrailSplits' public Valhalla service. `WalkingNavigation` adds preview/start/end/back/recalculate controls; `WalkingRouteProgress` consumes new accepted phone fixes; `RouteMapView` and `RouteMapGraphic` display the compact map without another rig or camera. Phone-up orientation follows the phone, not headset yaw. See `.agent-docs/systems/camera-phone-and-navigation.md` for the integration and provider boundaries.

Run these command files after compilation completes:

| Command file | Coverage and execution boundary |
| --- | --- |
| `WalkingRouteProviderRegression.cs` | Pure public parser and requested-endpoint checks with fabricated provider JSON; malformed responses, coordinate order, mode/snap/body/geometry limits and deterministic maneuver wording. No scene/network mutation. |
| `WalkingRouteProgressRegression.cs` | Public geographic progress API and fabricated routes/fixes; route position, maneuver progression, stale/invalid inputs, off-route and arrival behavior. No physical movement or network. |
| `RouteMapRegression.cs` | Public map projection/format/control checks. Keep the tile URL empty in fixtures so tests do not generate service traffic. Review its cleanup and Edit/Play Mode requirements before running. |
| `WalkingNavigationRegression.cs` | Public controller integration and recovery checks with isolated fixtures. Review the file's lifecycle requirements; do not claim a passing controller fixture proves a live network/headset journey. |

`Fixtures/BerlinTrailSplitsWalkingRoute.json` is a saved public Berlin-coordinate response, containing no user location or credentials. Its request was from **52.516247, 13.377485** to **52.515004, 13.351221** (latitude, longitude); the response endpoint snaps were 1.461 and 2.117 metres. The production parser accepted 55 geometry points and seven maneuvers, preserving 1,815.325 metres and 1,293.406 seconds. This checks real response shape, not current availability or campus-route quality. `BerlinWalkingRoute.json` is the historical OSRM candidate fixture; do not use it as evidence that the current transport works.

### Recorded stage-two validation: 2026-09-19

- Unity 6000.3.15f1 compilation succeeded. Three pre-existing obsolete-API compiler warnings remain in imported camera/Sentis samples; no compile errors.
- Unity-executed regressions: **57/57** provider parser/requested-endpoint checks, **48/48** route progress, **44/44** map projection/clipping, **39/39** existing phone/bearing, **73/73** Map recovery and **45/45** walking-page lifecycle/recovery. Total: **306/306** assertions. The provider count includes five `MatchesRequestedEndpoints` assertions. The two recovery fixtures ran in Play Mode, reused the existing EventSystem, restored selection and removed their temporary scenes.
- One live TrailSplits public-coordinate request over strict TLS 1.2 returned HTTP 200 and a walking-only response (12,835 bytes). No live user coordinates were used for that provider check.
- The final live Unity request also passed `MatchesRequestedEndpoints` before acceptance: 128 geometry points, four maneuvers, 1,889.439 metres and 1,338.722 seconds. This verifies the production HTTPS path with the requested-endpoint guard enabled.
- The initial FOSSGIS OSRM candidate worked in Windows HTTP diagnostics but failed in Unity with `Unable to complete SSL connection`. Strict TLS 1.2 negotiation failed, whereas TLS 1.3 succeeded on both FOSSGIS OSRM and Valhalla hosts. The final TrailSplits provider then succeeded through Unity's normal HTTPS client: **128 points, four maneuvers, 1,889.439 metres, 1,338.722 seconds**, using public Berlin coordinates **52.517037, 13.388860** to **52.529407, 13.397634** (latitude, longitude). Certificate validation was not disabled and no Unity upgrade/settings change was made. The saved fixture and live test used different requested endpoints and are distinct service responses.
- Main-scene checks: existing microphone focus, assigned controller/provider/renderer references, offline preview recovery and Back-to-search behavior. A first controller fixture omitted the scene's SelectOnEnable component; matching the actual wiring resolved its initial-focus assertion. Rendering exposed a missing CanvasRenderer on the custom overlay; the required component was added and the real panel successfully rechecked.
- `BeginRouteMapPreview.cs` followed by `InspectRouteMapPreview.cs` renders the current public fixture on the actual Map panel in Play Mode, with tiles deliberately disabled. Final overlay: **520 vertices**; text and credits: **zero overflow**. Preview zoom remained north-up across frames, guidance accepted phone-up mode, missing heading returned north-up, and stale location kept the last marker grey rather than jumping to reset coordinates. The inspection camera is temporary and is removed immediately. Stop Play Mode to discard all fixture values.
- Final Console: **four warning entries and five errors**, all in pre-existing Link/OpenXR/passthrough/MRUK or account-service categories. Errors: Insight Passthrough initialization, Android-only CameraSetNativeTexture/CameraGetLatestImage, MRUK space discovery and the known PassthroughCameraAccess.Update teardown NullReferenceException. No final Map exception was observed; the earlier overlay defect was fixed and revalidated.
- Final scene: saved/clean, one loaded scene, one OVRCameraRig and one EventSystem, Play Mode stopped, compile/import idle. Map Page and navigation panel are inactive as intended; controller/provider enabled; TrailSplits endpoint and OSM tile template restored. Display root scale and existing ten children are preserved.
- Live street-tile loading, a standalone Android build and physical phone/Quest walking/gesture acceptance remain unverified. Automated checks did not request OSM tiles. Spoken turn announcements are not implemented.
- The existing deployed phone `index.html` has not been modified or published. The optional local phone companion remains separate.

### Provider use during validation

Use mock responses and local fixtures for regression loops. The production routing client has a two-second request-start minimum, one request in flight globally, a 20-second timeout, two-mebibyte response limit and stale-callback cancellation. Its default endpoint is `https://api.trailsplits.com/route/v1`; it uses no account/key. HTTPS POST requests specify `costing: pedestrian`, `format: osrm`, `shape_format: geojson` and English metric directions. Before accepting a route, `MatchesRequestedEndpoints` independently checks that the first and last geometry points are within 100 metres of the original requested start and destination; small provider-reported snap values alone are insufficient. Never redirect these tests to a car demo or send a real user location merely to test a parser.

Observe [TrailSplits API usage conditions](https://trailsplits.com/api), [terms](https://trailsplits.com/about/terms) and [privacy policy](https://trailsplits.com/about/privacy): free for hobby/research/non-commercial use, no key, attribution to TrailSplits and OpenStreetMap, no tight request loops. Commercial or higher-volume use requires contacting the operator. This is a developer-preview service with no availability or accuracy guarantee. Keep the identifying app User-Agent and visible attribution. For street tiles, [OSMF's separate Standard tile policy](https://operations.osmfoundation.org/policies/tiles/) governs `https://tile.openstreetmap.org/{z}/{x}/{y}.png`: visible attribution, normal user viewport requests, cache reuse and no bulk/offline prefetch. Tests should leave tile access disabled unless specifically validating one visible human map view.

Physical acceptance should cover wrong room/destination recovery, screen close/reopen, heading loss, GPS loss, start point movement before Start, walking past a turn, sustained off-route position, explicit recalculation and arrival. Record device/build/scenario/results separately. Legacy phone accuracy is unknown and sensor timestamps are absent; successful rendering alone does not validate positional accuracy.
